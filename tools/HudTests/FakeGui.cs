// A stand-in for Unity's immediate-mode menu drawing (GUI, GUILayout, Event, GUIStyle, fonts). It follows
// Unity's rules where breaking them gives an error message in the game:
//  * every menu runs twice a frame, first to measure (Layout) and then to draw or react. If the second pass
//    asks for more controls than the first one measured, Unity throws "Getting control N's position...".
//  * every Begin... needs its End..., or Unity logs an error and the rest of the menu goes missing.
// It also works out where everything goes, with the widths of the game's real fonts, so the tests can press
// buttons where they are and notice words that don't fit. All it draws is kept in GuiLog.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace UnityEngine
{
    public enum EventType { MouseDown, MouseUp, MouseMove, MouseDrag, KeyDown, KeyUp, ScrollWheel, Repaint, Layout, Ignore = 11, Used }

    public enum KeyCode
    {
        None = 0, Backspace = 8, Tab = 9, Return = 13, Pause = 19, Escape = 27, Space = 32, Quote = 39, Comma = 44, Minus = 45, Period = 46, Slash = 47,
        Alpha0 = 48, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9, Semicolon = 59, Equals = 61,
        LeftBracket = 91, Backslash, RightBracket, BackQuote = 96,
        A = 97, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z, Delete = 127,
        Keypad0 = 256, Keypad1, Keypad2, Keypad3, Keypad4, Keypad5, Keypad6, Keypad7, Keypad8, Keypad9, KeypadPeriod, KeypadDivide, KeypadMultiply, KeypadMinus, KeypadPlus, KeypadEnter, KeypadEquals,
        UpArrow = 273, DownArrow, RightArrow, LeftArrow, Insert, Home, End, PageUp, PageDown,
        F1 = 282, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12, F13, F14, F15,
        Numlock = 300, CapsLock, ScrollLock, RightShift, LeftShift, RightControl, LeftControl, RightAlt, LeftAlt, RightCommand, LeftCommand, LeftWindows, RightWindows, AltGr = 313, Help = 315, Print, SysReq, Break, Menu,
        Mouse0 = 323, Mouse1, Mouse2, Mouse3, Mouse4, Mouse5, Mouse6,
    }

    public sealed class Event
    {
        public static Event current;
        public EventType type;
        public int button;
        public KeyCode keyCode;
        public char character;
        public Vector2 delta;
        public bool shift, control, alt, command;
        internal Vector2 ScreenMouse;
        /// <summary>In the space of the group being drawn, as in Unity.</summary>
        public Vector2 mousePosition => new Vector2(ScreenMouse.x / GUI.matrix.Size.x, ScreenMouse.y / GUI.matrix.Size.y) - GUI.Offset;
        public bool isKey => type == EventType.KeyDown || type == EventType.KeyUp;
        public bool isMouse => type <= EventType.MouseDrag;
        public void Use() { if (type != EventType.Layout && type != EventType.Repaint) type = EventType.Used; else GuiLog.Problem("Event.Use() during " + type); }
    }

    // ---------------------------------------------------------------- pictures and fonts

    public enum TextureFormat { RGBA32, RGB24 }
    public enum FilterMode { Point, Bilinear }
    public enum TextureWrapMode { Repeat, Clamp }
    public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }
    public class Texture : Object { public int width, height; public FilterMode filterMode; public TextureWrapMode wrapMode; }

    public class Texture2D : Texture
    {
        public Color32[] Pixels;
        public static readonly Texture2D whiteTexture = White();
        public Texture2D(int w, int h, TextureFormat f = TextureFormat.RGBA32, bool mips = false) { width = w; height = h; Pixels = new Color32[w * h]; }
        private static Texture2D White() { var t = new Texture2D(1, 1); t.SetPixel(0, 0, Color.white); return t; }
        public void SetPixel(int x, int y, Color c) => Pixels[y * width + x] = c;
        public void SetPixels32(Color32[] p) { if (p.Length != Pixels.Length) throw new ArgumentException("SetPixels32: wrong size"); Pixels = p; }
        public Color32[] GetPixels32() => Pixels;
        public Color[] GetPixels() => Array.ConvertAll(Pixels, c => (Color)c);
        public void ReadPixels(Rect r, int x, int y) { }
        public void Apply(bool mips = true, bool noLongerReadable = false) { }
        public byte[] EncodeToPNG() => new byte[] { 1 };
    }
    public static class ImageConversion
    {
        public static bool LoadImage(this Texture2D t, byte[] b, bool noRead = false) { t.width = 160; t.height = 100; t.Pixels = new Color32[16000]; return true; }
    }
    public static class ScreenCapture
    {
        public static Texture2D CaptureScreenshotAsTexture() => new Texture2D(Screen.width / 8, Screen.height / 8);
    }

    /// <summary>One of the game's own fonts: the letter widths are read from the font file, so words measure as they do in the game.</summary>
    public class Font : Object
    {
        public static string Folder; // Assets/Resources
        private static readonly Dictionary<string, Font> Made = new Dictionary<string, Font>();
        private readonly Dictionary<int, float> _width = new Dictionary<int, float>();
        public string File;
        public float Line = 1.2f;
        public static Font Find(string path)
        {
            if (Made.TryGetValue(path, out var f)) return f;
            string file = Path.Combine(Folder, path + ".ttf");
            return Made[path] = System.IO.File.Exists(file) ? new Font(file) : null;
        }
        public bool Has(int c) => _width.ContainsKey(c);
        public float Width(string s, int size)
        {
            float w = 0f;
            foreach (char c in s) w += _width.TryGetValue(c, out float k) ? k : char.IsSurrogate(c) ? 0.6f : 0.6f;
            return w * size;
        }
        private Font(string file)
        {
            File = file; name = Path.GetFileNameWithoutExtension(file);
            var b = System.IO.File.ReadAllBytes(file);
            int U(int o) => b[o] << 8 | b[o + 1];
            int S(int o) => (short)U(o);
            int L(int o) => U(o) << 16 | U(o + 2);
            var at = new Dictionary<string, int>();
            for (int k = 0, n = U(4); k < n; k++) at[Encoding.ASCII.GetString(b, 12 + k * 16, 4)] = L(12 + k * 16 + 8);
            float em = U(at["head"] + 18);
            Line = (S(at["hhea"] + 4) - S(at["hhea"] + 6) + S(at["hhea"] + 8)) / em;
            int metrics = U(at["hhea"] + 34), cmap = at["cmap"];
            for (int k = 0, n = U(cmap + 2); k < n; k++)
            {
                int t = cmap + L(cmap + 4 + k * 8 + 4);
                if (U(t) != 4) continue;
                int seg = U(t + 6);
                for (int s = 0; s < seg; s += 2)
                {
                    int end = U(t + 14 + s), start = U(t + 16 + seg + s), delta = U(t + 16 + seg * 2 + s), ro = t + 16 + seg * 3 + s, range = U(ro);
                    for (int c = start; c <= end && c != 0xFFFF; c++)
                    {
                        int g = range == 0 ? (c + delta) & 0xFFFF : U(ro + range + (c - start) * 2);
                        if (range != 0 && g != 0) g = (g + delta) & 0xFFFF;
                        if (g != 0) _width[c] = U(at["hmtx"] + Math.Min(g, metrics - 1) * 4) / em;
                    }
                }
                break;
            }
        }
    }

    // ---------------------------------------------------------------- styles

    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum TextClipping { Overflow, Clip }
    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
    public enum ImagePosition { ImageLeft, ImageAbove, ImageOnly, TextOnly }

    public class RectOffset
    {
        public int left, right, top, bottom;
        public RectOffset() { }
        public RectOffset(int l, int r, int t, int b) { left = l; right = r; top = t; bottom = b; }
        public int horizontal => left + right;
        public int vertical => top + bottom;
        public RectOffset Copy() => new RectOffset(left, right, top, bottom);
        public Rect Remove(Rect r) => new Rect(r.x + left, r.y + top, r.width - horizontal, r.height - vertical);
        public Rect Add(Rect r) => new Rect(r.x - left, r.y - top, r.width + horizontal, r.height + vertical);
    }

    public class GUIStyleState { public Texture2D background; public Color textColor; public GUIStyleState Copy() => (GUIStyleState)MemberwiseClone(); }

    public class GUIContent
    {
        public string text = "", tooltip = "";
        public Texture image;
        public static readonly GUIContent none = new GUIContent();
        public GUIContent() { }
        public GUIContent(string t) { text = t ?? ""; }
        public GUIContent(string t, string tip) { text = t ?? ""; tooltip = tip ?? ""; }
        public GUIContent(Texture i) { image = i; }
        public GUIContent(Texture i, string tip) { image = i; tooltip = tip ?? ""; }
        public GUIContent(string t, Texture i) { text = t ?? ""; image = i; }
        public GUIContent(string t, Texture i, string tip) { text = t ?? ""; image = i; tooltip = tip ?? ""; }
    }

    public class GUIStyle
    {
        public string name = "";
        public GUIStyleState normal = new GUIStyleState(), hover = new GUIStyleState(), active = new GUIStyleState(), focused = new GUIStyleState();
        public GUIStyleState onNormal = new GUIStyleState(), onHover = new GUIStyleState(), onActive = new GUIStyleState(), onFocused = new GUIStyleState();
        public RectOffset border = new RectOffset(), margin = new RectOffset(), padding = new RectOffset(), overflow = new RectOffset();
        public Font font;
        public int fontSize;
        public FontStyle fontStyle;
        public TextAnchor alignment;
        public TextClipping clipping;
        public ImagePosition imagePosition;
        public Vector2 contentOffset;
        public bool wordWrap, richText = true, stretchWidth = true, stretchHeight;
        public float fixedWidth, fixedHeight;
        public static readonly GUIStyle none = new GUIStyle { name = "none" };
        public GUIStyle() { }
        public GUIStyle(GUIStyle o)
        {
            if (o == null) throw new NullReferenceException("new GUIStyle(null)");
            name = o.name;
            normal = o.normal.Copy(); hover = o.hover.Copy(); active = o.active.Copy(); focused = o.focused.Copy();
            onNormal = o.onNormal.Copy(); onHover = o.onHover.Copy(); onActive = o.onActive.Copy(); onFocused = o.onFocused.Copy();
            border = o.border.Copy(); margin = o.margin.Copy(); padding = o.padding.Copy(); overflow = o.overflow.Copy();
            font = o.font; fontSize = o.fontSize; fontStyle = o.fontStyle; alignment = o.alignment; clipping = o.clipping; imagePosition = o.imagePosition;
            contentOffset = o.contentOffset; wordWrap = o.wordWrap; richText = o.richText; stretchWidth = o.stretchWidth; stretchHeight = o.stretchHeight;
            fixedWidth = o.fixedWidth; fixedHeight = o.fixedHeight;
        }
        public static implicit operator GUIStyle(string s) => GUI.skin.FindStyle(s) ?? throw new ArgumentException("No style " + s);

        public Font FontUsed => font ?? GUI.skin?.font;
        public int SizeUsed => fontSize > 0 ? fontSize : 13;
        public float lineHeight => Mathf.Ceil((FontUsed?.Line ?? 1.2f) * SizeUsed);
        internal float WordWidth(string s) => FontUsed != null ? FontUsed.Width(Plain(s), SizeUsed) : s.Length * 0.55f * SizeUsed;
        internal string Plain(string s) => richText && s.IndexOf('<') >= 0 ? System.Text.RegularExpressions.Regex.Replace(s, "</?(b|i|color|size)[^>]*>", "") : s;

        internal List<string> Lines(string text, float width)
        {
            var lines = new List<string>();
            foreach (var para in text.Split('\n'))
            {
                if (!wordWrap) { lines.Add(para); continue; }
                string line = "";
                foreach (var word in para.Split(' '))
                {
                    string tried = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && WordWidth(tried) > width + 0.01f) { lines.Add(line); line = word; }
                    else line = tried;
                }
                lines.Add(line);
            }
            return lines;
        }
        private bool ShowsImage(GUIContent c) => c.image != null && imagePosition != ImagePosition.TextOnly;
        public Vector2 CalcSize(GUIContent c)
        {
            float w = 0f, h = 0f;
            if (imagePosition != ImagePosition.ImageOnly)
            {
                var lines = c.text.Split('\n');
                foreach (var l in lines) w = Mathf.Max(w, WordWidth(l));
                h = lines.Length * lineHeight;
            }
            if (ShowsImage(c)) { w += c.image.width; h = Mathf.Max(h, c.image.height); }
            return new Vector2(fixedWidth > 0f ? fixedWidth : Mathf.Ceil(w) + padding.horizontal, fixedHeight > 0f ? fixedHeight : h + padding.vertical);
        }
        public float CalcHeight(GUIContent c, float width)
        {
            if (fixedHeight > 0f) return fixedHeight;
            float h = Lines(c.text, width - padding.horizontal).Count * lineHeight;
            if (ShowsImage(c)) h = Mathf.Max(h, Mathf.Min(c.image.height, c.image.height * (width - padding.horizontal) / Mathf.Max(1f, c.image.width)));
            return h + padding.vertical;
        }
        public void CalcMinMaxWidth(GUIContent c, out float min, out float max)
        {
            max = CalcSize(c).x;
            min = max;
            if (!wordWrap) return;
            min = 0f;
            foreach (var word in c.text.Split(' ', '\n')) min = Mathf.Max(min, WordWidth(word));
            min = Mathf.Min(max, Mathf.Ceil(min) + padding.horizontal);
        }
        public void Draw(Rect r, bool isHover, bool isActive, bool on, bool focus) => Draw(r, GUIContent.none, isHover, isActive, on, focus);
        public void Draw(Rect r, GUIContent c, bool isHover, bool isActive, bool on, bool focus)
        {
            if (Event.current.type != EventType.Repaint) throw new ArgumentException("GUIStyle.Draw outside Repaint");
            GuiLog.Add(this, r, c, on ? (isHover ? onHover : onNormal) : isActive ? active : isHover ? hover : normal);
        }
    }

    public class GUISettings { public Color cursorColor, selectionColor; }

    public class GUISkin : Object
    {
        public Font font;
        public GUISettings settings = new GUISettings();
        public GUIStyle box, label, textField, textArea, button, toggle, window, horizontalSlider, horizontalSliderThumb, verticalSlider, verticalSliderThumb;
        public GUIStyle horizontalScrollbar, horizontalScrollbarThumb, verticalScrollbar, verticalScrollbarThumb, scrollView, ButtonLeft, ButtonMid, ButtonRight;
        private static System.Reflection.FieldInfo[] Styles => Array.FindAll(typeof(GUISkin).GetFields(), f => f.FieldType == typeof(GUIStyle));
        public GUIStyle FindStyle(string n) { foreach (var f in Styles) if (f.Name == n) return (GUIStyle)f.GetValue(this); return null; }
        public GUISkin Copy()
        {
            var s = new GUISkin { font = font };
            foreach (var f in Styles) f.SetValue(s, new GUIStyle((GUIStyle)f.GetValue(this)));
            return s;
        }
        /// <summary>Unity's own skin, near enough (sizes from its defaults).</summary>
        public static GUISkin Default()
        {
            var s = new GUISkin();
            foreach (var f in Styles) f.SetValue(s, new GUIStyle { name = f.Name, margin = new RectOffset(4, 4, 4, 4) });
            foreach (var b in new[] { s.button, s.ButtonLeft, s.ButtonMid, s.ButtonRight }) { b.padding = new RectOffset(6, 6, 3, 3); b.alignment = TextAnchor.MiddleCenter; b.clipping = TextClipping.Clip; }
            s.label.padding = new RectOffset(0, 0, 3, 3); s.label.wordWrap = true; s.label.clipping = TextClipping.Clip;
            s.box.padding = new RectOffset(4, 4, 4, 4); s.box.alignment = TextAnchor.UpperCenter; s.box.clipping = TextClipping.Clip;
            s.textField.padding = s.textArea.padding = new RectOffset(3, 3, 3, 3); s.textField.clipping = TextClipping.Clip;
            s.toggle.padding = new RectOffset(15, 0, 3, 0); s.toggle.clipping = TextClipping.Clip;
            s.horizontalSlider.fixedHeight = 12f;
            s.scrollView.margin = new RectOffset();
            s.verticalScrollbar.fixedWidth = 15f; s.verticalScrollbar.margin = new RectOffset(1, 4, 4, 4);
            s.horizontalScrollbar.fixedHeight = 15f;
            return s;
        }
    }

    // ---------------------------------------------------------------- everything drawn

    /// <summary>What the menus drew in the last frame, where, and anything Unity would have complained about.</summary>
    public static class GuiLog
    {
        public sealed class Item
        {
            public Rect Rect, Clip;      // in menu units, from the top left of the screen
            public float Scale;
            public string Kind, Text, Tip;
            public GUIStyle Style;
            public Texture Image;
            public Texture2D Back;
            public ScaleMode Fit;
            public Color Ink, Tint, BackTint;
            public bool Enabled, On;
            public int Id;
            public bool Seen => Rect.width > 0f && Rect.Overlaps(Clip);
        }
        public static readonly List<Item> Items = new List<Item>();
        /// <summary>Things to press: buttons, tick boxes, sliders and text boxes.</summary>
        public static readonly List<Item> Controls = new List<Item>();
        /// <summary>Contents that are bigger than the room they were given.</summary>
        public static readonly List<string> TooBig = new List<string>();
        public static readonly List<string> Problems = new List<string>();
        public static void Problem(string p) => Problems.Add(p);
        public static void Clear() { Items.Clear(); Controls.Clear(); }

        internal static Item Make(Rect r) => new Item
        {
            Rect = new Rect(r.x + GUI.Offset.x, r.y + GUI.Offset.y, r.width, r.height), Clip = GUI.Clip, Scale = GUI.matrix.Size.x,
            Tint = GUI.color, BackTint = GUI.color * GUI.backgroundColor, Enabled = GUI.enabled,
        };
        internal static void Add(GUIStyle s, Rect r, GUIContent c, GUIStyleState st, bool on = false)
        {
            if (float.IsNaN(r.x + r.y + r.width + r.height)) Problem("Drawn at a place that is not a number: " + c.text);
            var i = Make(r);
            i.Kind = "style"; i.Style = s; i.Text = c.text; i.Tip = c.tooltip; i.Image = c.image; i.Back = st.background; i.On = on;
            i.Ink = st.textColor * GUI.contentColor * GUI.color;
            Items.Add(i);
        }
        internal static void AddPicture(Rect r, Texture t, ScaleMode fit)
        {
            var i = Make(r);
            i.Kind = "picture"; i.Image = t; i.Fit = fit; i.Text = "";
            Items.Add(i);
        }
        internal static void AddControl(string kind, Rect r, GUIContent c, int id, bool on = false)
        {
            var i = Make(r);
            i.Kind = kind; i.Text = c.text; i.Tip = c.tooltip; i.Id = id; i.On = on;
            Controls.Add(i);
        }
    }

    // ---------------------------------------------------------------- controls at a given place

    public static class GUIUtility
    {
        public static int hotControl, keyboardControl;
        public static string systemCopyBuffer = "";
        internal static int NextId;
        public static int GetControlID(FocusType f = FocusType.Passive) => ++NextId;
        public static void RotateAroundPivot(float angle, Vector2 pivot) { }
        public static void ExitGUI() => throw new ExitGUIException();
    }
    public enum FocusType { Passive, Keyboard }
    public sealed class ExitGUIException : Exception { }

    public static class GUI
    {
        public static Color color = Color.white, contentColor = Color.white, backgroundColor = Color.white;
        public static bool enabled = true, changed;
        public static Matrix4x4 matrix = Matrix4x4.identity;
        public static GUISkin skin;
        public static string tooltip = "";
        public static int depth;
        internal struct Group { public Vector2 Offset; public Rect Clip; public string Kind; }
        internal static readonly List<Group> Groups = new List<Group>();
        internal static Vector2 Offset => Groups.Count > 0 ? Groups[Groups.Count - 1].Offset : Vector2.zero;
        internal static Rect Clip => Groups.Count > 0 ? Groups[Groups.Count - 1].Clip : new Rect(0f, 0f, Screen.width / matrix.Size.x, Screen.height / matrix.Size.y);

        internal static void Push(Rect r, Vector2 scroll, string kind)
        {
            var c = Clip; var o = Offset;
            var abs = new Rect(r.x + o.x, r.y + o.y, r.width, r.height);
            float x0 = Mathf.Max(c.x, abs.x), y0 = Mathf.Max(c.y, abs.y);
            Groups.Add(new Group
            {
                Offset = new Vector2(abs.x - scroll.x, abs.y - scroll.y), Kind = kind,
                Clip = new Rect(x0, y0, Mathf.Max(0f, Mathf.Min(c.xMax, abs.xMax) - x0), Mathf.Max(0f, Mathf.Min(c.yMax, abs.yMax) - y0)),
            });
        }
        internal static void Pop(string kind)
        {
            if (Groups.Count == 0) { GuiLog.Problem("GUI Error: You are popping more GUIClips than you are pushing. Make sure they are balanced"); return; }
            string was = Groups[Groups.Count - 1].Kind;
            if (was != kind) GuiLog.Problem("End of a " + kind + " while a " + was + " is still open");
            Groups.RemoveAt(Groups.Count - 1);
        }

        private static bool Hovering(Rect r) => r.Contains(Event.current.mousePosition)
            && Clip.Contains(Event.current.mousePosition + Offset);
        private static void Tip(Rect r, GUIContent c) { if (Event.current.type == EventType.Repaint && c.tooltip.Length > 0 && Hovering(r)) tooltip = c.tooltip; }

        public static void BeginGroup(Rect r) => Push(r, Vector2.zero, "group");
        public static void EndGroup() => Pop("group");

        public static void Label(Rect r, string t) => Label(r, new GUIContent(t), skin.label);
        public static void Label(Rect r, string t, GUIStyle s) => Label(r, new GUIContent(t), s);
        public static void Label(Rect r, Texture t) => Label(r, new GUIContent(t), skin.label);
        public static void Label(Rect r, GUIContent c, GUIStyle s) => Box(r, c, s);
        public static void Box(Rect r, string t) => Box(r, new GUIContent(t), skin.box);
        public static void Box(Rect r, string t, GUIStyle s) => Box(r, new GUIContent(t), s);
        public static void Box(Rect r, GUIContent c, GUIStyle s)
        {
            if (s == null) throw new NullReferenceException("A style is null for " + c.text);
            if (Event.current.type != EventType.Repaint) return;
            Tip(r, c);
            GuiLog.Add(s, r, c, s.normal);
        }
        public static void DrawTexture(Rect r, Texture t, ScaleMode m = ScaleMode.StretchToFill, bool blend = true)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (t == null) { GuiLog.Problem("null texture passed to GUI.DrawTexture"); return; }
            GuiLog.AddPicture(r, t, m);
        }

        public static bool Button(Rect r, string t) => Button(r, new GUIContent(t), skin.button);
        public static bool Button(Rect r, string t, GUIStyle s) => Button(r, new GUIContent(t), s);
        public static bool Button(Rect r, Texture t) => Button(r, new GUIContent(t), skin.button);
        public static bool Button(Rect r, Texture t, GUIStyle s) => Button(r, new GUIContent(t), s);
        public static bool Toggle(Rect r, bool on, GUIContent c) => Toggle(r, on, c, skin.toggle);
        public static void Label(Rect r, GUIContent c) => Label(r, c, skin.label);
        public static void Box(Rect r, GUIContent c) => Box(r, c, skin.box);
        public static bool Button(Rect r, GUIContent c) => Button(r, c, skin.button);
        public static bool Button(Rect r, GUIContent c, GUIStyle s) => Press(r, false, c, s, "button");
        public static bool Toggle(Rect r, bool on, string t) => Toggle(r, on, new GUIContent(t), skin.toggle);
        public static bool Toggle(Rect r, bool on, string t, GUIStyle s) => Toggle(r, on, new GUIContent(t), s);
        public static bool Toggle(Rect r, bool on, GUIContent c, GUIStyle s) => Press(r, on, c, s, "toggle") ? !on : on;

        internal static bool Press(Rect r, bool on, GUIContent c, GUIStyle s, string kind)
        {
            if (s == null) throw new NullReferenceException("A style is null for " + c.text);
            int id = GUIUtility.GetControlID();
            var e = Event.current;
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (enabled && Hovering(r)) { GUIUtility.hotControl = id; e.Use(); }
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != id) break;
                    GUIUtility.hotControl = 0;
                    e.Use();
                    if (enabled && Hovering(r)) { changed = true; return true; }
                    break;
                case EventType.Repaint:
                    Tip(r, c);
                    bool hot = enabled && Hovering(r);
                    GuiLog.Add(s, r, c, on ? (hot ? s.onHover : s.onNormal) : hot ? s.hover : s.normal, on);
                    GuiLog.AddControl(kind, r, c, id, on);
                    break;
            }
            return false;
        }

        internal static float Slider(Rect r, float v, float a, float b)
        {
            int id = GUIUtility.GetControlID();
            var e = Event.current;
            if (e.type == EventType.MouseDown && enabled && Hovering(r) || (e.type == EventType.MouseDrag && GUIUtility.hotControl == id))
            {
                GUIUtility.hotControl = id;
                v = Mathf.Lerp(a, b, (e.mousePosition.x - r.x - 9f) / Mathf.Max(1f, r.width - 18f));
                changed = true;
                e.Use();
            }
            else if (e.type == EventType.MouseUp && GUIUtility.hotControl == id) { GUIUtility.hotControl = 0; e.Use(); }
            else if (e.type == EventType.Repaint)
            {
                skin.horizontalSlider.Draw(r, false, false, false, false);
                float k = b == a ? 0f : (v - a) / (b - a);
                GuiLog.AddPicture(new Rect(r.x + k * (r.width - 18f), r.y, 18f, 18f), skin.horizontalSliderThumb.normal.background ?? Texture2D.whiteTexture, ScaleMode.StretchToFill);
                GuiLog.AddControl("slider", r, GUIContent.none, id);
            }
            return v;
        }

        internal static string Field(Rect r, string t, int max, GUIStyle s)
        {
            int id = GUIUtility.GetControlID(FocusType.Keyboard);
            var e = Event.current;
            t = t ?? "";
            if (e.type == EventType.MouseDown) { if (enabled && Hovering(r)) { GUIUtility.keyboardControl = id; e.Use(); } else if (GUIUtility.keyboardControl == id) GUIUtility.keyboardControl = 0; }
            else if (e.type == EventType.KeyDown && GUIUtility.keyboardControl == id && enabled)
            {
                if (e.keyCode == KeyCode.Backspace) { if (t.Length > 0) t = t.Substring(0, t.Length - 1); changed = true; e.Use(); }
                else if (e.character >= ' ') { t += e.character; changed = true; e.Use(); }
            }
            else if (e.type == EventType.Repaint) { GuiLog.Add(s, r, new GUIContent(t), s.normal); GuiLog.AddControl("text", r, new GUIContent(t), id); }
            return max > 0 && t.Length > max ? t.Substring(0, max) : t;
        }
        public static void FocusControl(string n) { if (string.IsNullOrEmpty(n)) GUIUtility.keyboardControl = 0; }
        public static void SetNextControlName(string n) { }
    }

    // ---------------------------------------------------------------- laying things out

    public sealed class GUILayoutOption { internal string Kind; internal float Value; }

    internal class Entry
    {
        public float MinW, MaxW, MinH, MaxH;
        public Rect Rect;
        public int StretchW, StretchH;
        public bool ForMargin = true;
        public GUIStyle Style = GUIStyle.none;
        public GUIContent Wrapped; // words whose height depends on the width
        public bool FixedH;
        public string What = "";
        public virtual int MarginLeft => Style.margin.left;
        public virtual int MarginRight => Style.margin.right;
        public virtual int MarginTop => Style.margin.top;
        public virtual int MarginBottom => Style.margin.bottom;
        public virtual void CalcWidth() { }
        public virtual void CalcHeight()
        {
            if (Wrapped == null || FixedH) return;
            MinH = MaxH = Style.CalcHeight(Wrapped, Rect.width);
        }
        public virtual void SetHorizontal(float x, float w) { Rect.x = x; Rect.width = w; }
        public virtual void SetVertical(float y, float h) { Rect.y = y; Rect.height = h; }
        public void Apply(GUILayoutOption[] options)
        {
            if (options == null) return;
            foreach (var o in options)
                switch (o.Kind)
                {
                    case "Width": MinW = MaxW = o.Value; StretchW = 0; break;
                    case "Height": MinH = MaxH = o.Value; StretchH = 0; FixedH = true; break;
                    case "MinWidth": MinW = o.Value; if (MaxW < MinW) MaxW = MinW; break;
                    case "MaxWidth": MaxW = o.Value; if (MinW > MaxW) MinW = MaxW; StretchW = 0; break;
                    case "MinHeight": MinH = o.Value; if (MaxH < MinH) MaxH = MinH; break;
                    case "MaxHeight": MaxH = o.Value; if (MinH > MaxH) MinH = MaxH; StretchH = 0; break;
                    case "ExpandWidth": StretchW = (int)o.Value; break;
                    case "ExpandHeight": StretchH = (int)o.Value; break;
                }
        }
    }

    internal class LayoutGroup : Entry
    {
        public readonly List<Entry> Entries = new List<Entry>();
        public bool Vertical = true, OwnSpace;
        public string Kind = "group";
        public int Cursor;
        public bool FixedW;
        private float _childMinW, _childMaxW, _childMinH, _childMaxH;
        private int _stretchX, _stretchY, _ml, _mr, _mt, _mb;
        public override int MarginLeft => Style == GUIStyle.none ? _ml : Style.margin.left;
        public override int MarginRight => Style == GUIStyle.none ? _mr : Style.margin.right;
        public override int MarginTop => Style == GUIStyle.none ? _mt : Style.margin.top;
        public override int MarginBottom => Style == GUIStyle.none ? _mb : Style.margin.bottom;

        public Entry Next()
        {
            if (Cursor < Entries.Count) return Entries[Cursor++];
            if (Event.current.type == EventType.Repaint)
                throw new ArgumentException("Getting control " + Cursor + "'s position in a group with only " + Entries.Count + " controls when doing repaint\nAborting");
            Cursor++;
            return null;
        }

        public override void CalcWidth()
        {
            bool first = true; int last = 0;
            _childMinW = _childMaxW = 0f; _stretchX = 0; _ml = _mr = 0;
            foreach (var e in Entries)
            {
                e.CalcWidth();
                _stretchX += e.StretchW;
                if (Vertical)
                {
                    if (!e.ForMargin) continue;
                    if (first) { _ml = e.MarginLeft; _mr = e.MarginRight; first = false; }
                    else { _ml = Mathf.Min(_ml, e.MarginLeft); _mr = Mathf.Min(_mr, e.MarginRight); }
                    _childMinW = Mathf.Max(_childMinW, e.MinW + e.MarginLeft + e.MarginRight);
                    _childMaxW = Mathf.Max(_childMaxW, e.MaxW + e.MarginLeft + e.MarginRight);
                }
                else
                {
                    int gap = 0;
                    if (e.ForMargin) { if (first) { _ml = e.MarginLeft; first = false; } else gap = Mathf.Max(last, e.MarginLeft); last = e.MarginRight; _mr = last; }
                    _childMinW += e.MinW + gap; _childMaxW += e.MaxW + gap;
                }
            }
            if (Vertical) { _childMinW -= _ml + _mr; _childMaxW -= _ml + _mr; }
            float pad = Style == GUIStyle.none ? 0f : Mathf.Max(Style.padding.left, _ml) + Mathf.Max(Style.padding.right, _mr);
            if (FixedW || OwnSpace) return;
            MinW = Mathf.Max(MinW, _childMinW + pad);
            if (MaxW == 0f) { StretchW += _stretchX + (Style != GUIStyle.none && Style.stretchWidth ? 1 : 0); MaxW = _childMaxW + pad; }
            MaxW = Mathf.Max(MaxW, MinW);
        }

        public override void SetHorizontal(float x, float w)
        {
            base.SetHorizontal(x, w);
            if (OwnSpace) x = 0f;
            bool plain = Style == GUIStyle.none;
            if (Vertical)
            {
                foreach (var e in Entries)
                {
                    float l = plain ? e.MarginLeft - MarginLeft : Mathf.Max(e.MarginLeft, Style.padding.left);
                    float r = plain ? e.MarginRight - MarginRight : Mathf.Max(e.MarginRight, Style.padding.right);
                    float room = w - l - r;
                    e.SetHorizontal(x + l, e.StretchW != 0 ? room : Mathf.Clamp(room, e.MinW, e.MaxW));
                }
                return;
            }
            if (!plain)
            {
                float l = Style.padding.left, r = Style.padding.right;
                if (Entries.Count > 0) { l = Mathf.Max(l, _ml); r = Mathf.Max(r, _mr); }
                x += l; w -= l + r;
            }
            Share(w, _childMinW, _childMaxW, _stretchX, out float k, out float each);
            int last = 0; bool first = true;
            foreach (var e in Entries)
            {
                float ew = Mathf.Lerp(e.MinW, e.MaxW, k) + each * e.StretchW;
                if (e.ForMargin) { x += first ? 0 : Mathf.Max(last, e.MarginLeft); first = false; last = e.MarginRight; }
                e.SetHorizontal(Mathf.Round(x), Mathf.Round(ew));
                x += ew;
            }
        }

        private static void Share(float room, float min, float max, int stretch, out float k, out float each)
        {
            k = max > min ? Mathf.Clamp01((room - min) / (max - min)) : 0f;
            each = room > max && stretch > 0 ? (room - max) / stretch : 0f;
        }

        public override void CalcHeight()
        {
            bool first = true; int last = 0;
            _childMinH = _childMaxH = 0f; _stretchY = 0; _mt = _mb = 0;
            foreach (var e in Entries)
            {
                e.CalcHeight();
                _stretchY += e.StretchH;
                if (!Vertical)
                {
                    if (!e.ForMargin) continue;
                    if (first) { _mt = e.MarginTop; _mb = e.MarginBottom; first = false; }
                    else { _mt = Mathf.Min(_mt, e.MarginTop); _mb = Mathf.Min(_mb, e.MarginBottom); }
                    _childMinH = Mathf.Max(_childMinH, e.MinH);
                    _childMaxH = Mathf.Max(_childMaxH, e.MaxH);
                }
                else
                {
                    int gap = 0;
                    if (e.ForMargin) { if (first) { _mt = e.MarginTop; first = false; } else gap = Mathf.Max(last, e.MarginTop); last = e.MarginBottom; _mb = last; }
                    _childMinH += e.MinH + gap; _childMaxH += e.MaxH + gap;
                }
            }
            float pad = Style == GUIStyle.none ? 0f : Mathf.Max(Style.padding.top, _mt) + Mathf.Max(Style.padding.bottom, _mb);
            if (OwnSpace && Kind == "scroll view") { if (!FixedH) { MinH = Mathf.Max(MinH, 32f); MaxH = Mathf.Max(MaxH, _childMaxH + pad); StretchH = 1; } return; }
            if (OwnSpace || FixedH) return;
            MinH = Mathf.Max(MinH, _childMinH + pad);
            if (MaxH == 0f) { StretchH += _stretchY; MaxH = _childMaxH + pad; }
            MaxH = Mathf.Max(MaxH, MinH);
        }

        public override void SetVertical(float y, float h)
        {
            base.SetVertical(y, h);
            if (OwnSpace) y = 0f;
            if (OwnSpace && Kind == "scroll view") h = Mathf.Max(h, _childMinH);
            else if (OwnSpace && _childMinH > h + 1f) GuiLog.TooBig.Add(string.Format("{0:0} high in {1:0} ({3:0} wide): {2}", _childMinH, h, Describe(), Rect.width));
            if (OwnSpace && _childMinW > Rect.width + 1f) 
            {
                var widest = Entries[0];
                foreach (var e in Entries) if (e.MinW + e.MarginLeft + e.MarginRight > widest.MinW + widest.MarginLeft + widest.MarginRight) widest = e;
                GuiLog.TooBig.Add(string.Format("{0:0} wide in {1:0}: {2}, widest at \"{3}\"", _childMinW, Rect.width, Describe(), widest is LayoutGroup w ? w.Describe() : widest.What));
            }
            bool plain = Style == GUIStyle.none;
            if (!Vertical)
            {
                foreach (var e in Entries)
                {
                    float t = plain ? e.MarginTop - MarginTop : Mathf.Max(e.MarginTop, Style.padding.top);
                    float b = plain ? e.MarginBottom - MarginBottom : Mathf.Max(e.MarginBottom, Style.padding.bottom);
                    float room = h - t - b;
                    e.SetVertical(y + t, e.StretchH != 0 ? room : Mathf.Clamp(room, e.MinH, e.MaxH));
                }
                return;
            }
            if (!plain)
            {
                float t = Style.padding.top, b = Style.padding.bottom;
                if (Entries.Count > 0) { t = Mathf.Max(t, _mt); b = Mathf.Max(b, _mb); }
                y += t; h -= t + b;
            }
            Share(h, _childMinH, _childMaxH, _stretchY, out float k, out float each);
            int last = 0; bool first = true;
            foreach (var e in Entries)
            {
                float eh = Mathf.Lerp(e.MinH, e.MaxH, k) + each * e.StretchH;
                if (e.ForMargin) { y += first ? 0 : Mathf.Max(last, e.MarginTop); first = false; last = e.MarginBottom; }
                e.SetVertical(Mathf.Round(y), Mathf.Round(eh));
                y += eh;
            }
        }

        public float ContentHeight => _childMinH;
        public string Describe()
        {
            foreach (var e in Entries)
            {
                string s = e is LayoutGroup g ? g.Describe() : e.What;
                if (s.Length > 0) return s;
            }
            return "";
        }

        /// <summary>Names a place where the drawing pass asked for fewer controls than were measured (things end up in the wrong place).</summary>
        public void CheckAllUsed()
        {
            if (Cursor != Entries.Count) GuiLog.Problem("Measured " + Entries.Count + " controls but drew " + Cursor + " in: " + Describe());
            foreach (var e in Entries) if (e is LayoutGroup g) g.CheckAllUsed();
        }
    }

    public static class GUILayoutUtility
    {
        internal static LayoutGroup Top = new LayoutGroup { Kind = "screen", OwnSpace = true };
        internal static LayoutGroup Areas = new LayoutGroup { Kind = "areas" };
        internal static readonly List<LayoutGroup> Open = new List<LayoutGroup>();
        internal static readonly List<LayoutGroup> Fresh = new List<LayoutGroup>(); // made after the event was used, so measured by nobody
        private static Rect _last;

        internal static void Begin(EventType t)
        {
            Open.Clear();
            if (t == EventType.Layout) { GuiLog.TooBig.Clear(); Top = new LayoutGroup { Kind = "screen", OwnSpace = true }; Areas = new LayoutGroup { Kind = "areas" }; }
            else { Rewind(Top); Rewind(Areas); }
            Open.Add(Top);
        }
        private static void Rewind(LayoutGroup g) { g.Cursor = 0; foreach (var e in g.Entries) if (e is LayoutGroup c) Rewind(c); }
        internal static void End(EventType was)
        {
            if (Open.Count != 1) GuiLog.Problem("GUI Error: Invalid GUILayout state. Verify that all layout Begin/End calls match. Still open: " + Open[Open.Count - 1].Kind + " " + Open[Open.Count - 1].Describe());
            if (GUI.Groups.Count != 0) { GuiLog.Problem("GUI Error: You are pushing more GUIClips than you are popping. Make sure they are balanced"); GUI.Groups.Clear(); }
            if (was == EventType.Layout)
            {
                Place(Top, new Rect(0f, 0f, Screen.width / GUI.matrix.Size.x, Screen.height / GUI.matrix.Size.y));
                foreach (LayoutGroup a in Areas.Entries) Place(a, a.Rect);
            }
            else if (was == EventType.Repaint) { Areas.CheckAllUsed(); Top.CheckAllUsed(); }
        }
        private static void Place(LayoutGroup g, Rect r) { g.CalcWidth(); g.SetHorizontal(r.x, r.width); g.CalcHeight(); g.SetVertical(r.y, r.height); }

        internal static LayoutGroup Now => Open[Open.Count - 1];
        private static bool Measuring => Event.current.type == EventType.Layout || Event.current.type == EventType.Used;

        internal static LayoutGroup BeginGroup(string kind, bool vertical, GUIStyle style, GUILayoutOption[] options)
        {
            LayoutGroup g;
            if (Measuring)
            {
                g = new LayoutGroup { Kind = kind, Vertical = vertical, Style = style ?? GUIStyle.none, OwnSpace = kind == "scroll view" };
                g.Apply(options);
                if (options != null) foreach (var o in options) if (o.Kind == "Width") g.FixedW = true;
                if (kind == "scroll view" && !g.FixedW) { g.StretchW = 1; }
                if (Event.current.type == EventType.Layout) Now.Entries.Add(g);
            }
            else
            {
                var e = Now.Next();
                g = e as LayoutGroup;
                if (e == null) throw new ArgumentException("Getting control " + (Now.Cursor - 1) + "'s position in a group with only " + Now.Entries.Count + " controls when doing " + Event.current.type);
                if (g == null || g.Kind != kind) throw new ArgumentException("GUILayout: Mismatched LayoutGroup." + Event.current.type + ": wanted a " + kind + ", measured " + (g != null ? g.Kind : "a control") + " " + e.What);
            }
            Open.Add(g);
            return g;
        }
        internal static void EndGroup(string kind)
        {
            if (Open.Count <= 1) { GuiLog.Problem("EndLayoutGroup: BeginLayoutGroup must be called first."); return; }
            if (Now.Kind != kind) GuiLog.Problem("End of a " + kind + " while a " + Now.Kind + " is still open: " + Now.Describe());
            _last = Now.Rect;
            Open.RemoveAt(Open.Count - 1);
        }
        internal static LayoutGroup BeginArea(Rect r)
        {
            LayoutGroup g;
            if (Measuring)
            {
                g = new LayoutGroup { Kind = "area", OwnSpace = true, Rect = r, Style = GUIStyle.none };
                if (Event.current.type == EventType.Layout) Areas.Entries.Add(g);
            }
            else g = Areas.Next() as LayoutGroup ?? throw new ArgumentException("No area was measured for this one");
            if (Event.current.type == EventType.Repaint && g.Kind == "area" && (Mathf.Abs(g.Rect.width - r.width) > 1f || Mathf.Abs(g.Rect.height - r.height) > 1f))
                GuiLog.Problem("Area measured as " + g.Rect + " but drawn as " + r + ": " + g.Describe());
            Open.Add(g);
            return g;
        }

        public static Rect GetRect(GUIContent c, GUIStyle s, params GUILayoutOption[] options)
        {
            if (s == null) throw new NullReferenceException("A style is null for " + c.text);
            if (Event.current.type == EventType.Layout)
            {
                var e = new Entry { Style = s, StretchW = s.stretchWidth ? 1 : 0, StretchH = s.stretchHeight ? 1 : 0, What = c.text };
                if (s.wordWrap && c.text.Length > 0) { e.Wrapped = c; s.CalcMinMaxWidth(c, out e.MinW, out e.MaxW); }
                else { var z = s.CalcSize(c); e.MinW = e.MaxW = z.x; e.MinH = e.MaxH = z.y; }
                if (s.fixedWidth > 0f) { e.MinW = e.MaxW = s.fixedWidth; e.StretchW = 0; }
                e.Apply(options);
                Now.Entries.Add(e);
                return new Rect(0f, 0f, 1f, 1f);
            }
            return Get();
        }
        private static Rect Get()
        {
            if (Event.current.type == EventType.Used) return new Rect(0f, 0f, 1f, 1f);
            var e = Now.Next();
            if (e is LayoutGroup g) GuiLog.Problem("Measured a " + g.Kind + " where a control is drawn: " + g.Describe());
            return _last = e != null ? e.Rect : new Rect(0f, 0f, 1f, 1f);
        }
        public static Rect GetRect(float w, float h, params GUILayoutOption[] o) => GetRect(w, h, GUIStyle.none, o);
        public static Rect GetRect(float w, float h, GUIStyle s, params GUILayoutOption[] options)
        {
            if (Event.current.type != EventType.Layout) return Get();
            var e = new Entry { Style = s, MinW = w, MaxW = w, MinH = h, MaxH = h };
            e.Apply(options);
            Now.Entries.Add(e);
            return new Rect(0f, 0f, 1f, 1f);
        }
        internal static void Space(float size, int stretch)
        {
            if (Event.current.type != EventType.Layout) { if (Event.current.type != EventType.Used) { var gap = Now.Next(); if (gap != null) _last = gap.Rect; } return; }
            bool v = Now.Vertical;
            Now.Entries.Add(new Entry { ForMargin = false, MinW = v ? 0f : size, MaxW = v ? 0f : size, MinH = v ? size : 0f, MaxH = v ? size : 0f, StretchW = v ? 0 : stretch, StretchH = v ? stretch : 0 });
        }
        public static Rect GetLastRect() => Event.current.type == EventType.Layout || Event.current.type == EventType.Used ? new Rect(0f, 0f, 1f, 1f) : _last;
    }

    public static class GUILayout
    {
        private static GUILayoutOption Opt(string k, float v) => new GUILayoutOption { Kind = k, Value = v };
        public static GUILayoutOption Width(float v) => Opt("Width", v);
        public static GUILayoutOption Height(float v) => Opt("Height", v);
        public static GUILayoutOption MinWidth(float v) => Opt("MinWidth", v);
        public static GUILayoutOption MaxWidth(float v) => Opt("MaxWidth", v);
        public static GUILayoutOption MinHeight(float v) => Opt("MinHeight", v);
        public static GUILayoutOption MaxHeight(float v) => Opt("MaxHeight", v);
        public static GUILayoutOption ExpandWidth(bool v) => Opt("ExpandWidth", v ? 1f : 0f);
        public static GUILayoutOption ExpandHeight(bool v) => Opt("ExpandHeight", v ? 1f : 0f);

        public static void Label(string t, params GUILayoutOption[] o) => Label(new GUIContent(t), GUI.skin.label, o);
        public static void Label(string t, GUIStyle s, params GUILayoutOption[] o) => Label(new GUIContent(t), s, o);
        public static void Label(Texture t, params GUILayoutOption[] o) => Label(new GUIContent(t), GUI.skin.label, o);
        public static void Label(Texture t, GUIStyle s, params GUILayoutOption[] o) => Label(new GUIContent(t), s, o);
        public static void Label(GUIContent c, params GUILayoutOption[] o) => Label(c, GUI.skin.label, o);
        public static void Label(GUIContent c, GUIStyle s, params GUILayoutOption[] o) => GUI.Label(GUILayoutUtility.GetRect(c, s, o), c, s);
        public static void Box(GUIContent c, GUIStyle s, params GUILayoutOption[] o) => GUI.Box(GUILayoutUtility.GetRect(c, s, o), c, s);
        public static void Box(GUIContent c, params GUILayoutOption[] o) => Box(c, GUI.skin.box, o);
        public static void Box(string t, GUIStyle s, params GUILayoutOption[] o) => Box(new GUIContent(t), s, o);
        public static void Box(Texture t, params GUILayoutOption[] o) => Box(new GUIContent(t), GUI.skin.box, o);
        public static bool Button(string t, params GUILayoutOption[] o) => Button(new GUIContent(t), GUI.skin.button, o);
        public static bool Button(string t, GUIStyle s, params GUILayoutOption[] o) => Button(new GUIContent(t), s, o);
        public static bool Button(Texture t, params GUILayoutOption[] o) => Button(new GUIContent(t), GUI.skin.button, o);
        public static bool Button(Texture t, GUIStyle s, params GUILayoutOption[] o) => Button(new GUIContent(t), s, o);
        public static bool Button(GUIContent c, params GUILayoutOption[] o) => Button(c, GUI.skin.button, o);
        public static bool Button(GUIContent c, GUIStyle s, params GUILayoutOption[] o) => GUI.Button(GUILayoutUtility.GetRect(c, s, o), c, s);
        public static bool Toggle(bool on, string t, params GUILayoutOption[] o) => Toggle(on, new GUIContent(t), GUI.skin.toggle, o);
        public static bool Toggle(bool on, string t, GUIStyle s, params GUILayoutOption[] o) => Toggle(on, new GUIContent(t), s, o);
        public static bool Toggle(bool on, GUIContent c, params GUILayoutOption[] o) => Toggle(on, c, GUI.skin.toggle, o);
        public static bool Toggle(bool on, GUIContent c, GUIStyle s, params GUILayoutOption[] o) => GUI.Toggle(GUILayoutUtility.GetRect(c, s, o), on, c, s);
        public static float HorizontalSlider(float v, float a, float b, params GUILayoutOption[] o) => GUI.Slider(GUILayoutUtility.GetRect(new GUIContent(""), GUI.skin.horizontalSlider, o), v, a, b);
        public static string TextField(string t, params GUILayoutOption[] o) => TextField(t, -1, GUI.skin.textField, o);
        public static string TextField(string t, int max, params GUILayoutOption[] o) => TextField(t, max, GUI.skin.textField, o);
        public static string TextField(string t, int max, GUIStyle s, params GUILayoutOption[] o) => GUI.Field(GUILayoutUtility.GetRect(new GUIContent(t), s, o), t, max, s);

        public static int Toolbar(int at, string[] t, params GUILayoutOption[] o) => Grid(at, t, t.Length, GUI.skin.button, o);
        public static int Toolbar(int at, string[] t, GUIStyle s, params GUILayoutOption[] o) => Grid(at, t, t.Length, s, o);
        public static int SelectionGrid(int at, string[] t, int across, params GUILayoutOption[] o) => Grid(at, t, across, GUI.skin.button, o);
        public static int SelectionGrid(int at, string[] t, int across, GUIStyle s, params GUILayoutOption[] o) => Grid(at, t, across, s, o);
        private static int Grid(int at, string[] t, int across, GUIStyle s, GUILayoutOption[] options)
        {
            int rows = (t.Length + across - 1) / Math.Max(1, across);
            float w = 0f, h = 0f;
            foreach (var x in t) { var z = s.CalcSize(new GUIContent(x)); w = Mathf.Max(w, z.x); h = Mathf.Max(h, z.y); }
            Rect r;
            if (Event.current.type == EventType.Layout)
            {
                var e = new Entry { Style = s, StretchW = 1, MinW = w * across + 4f * (across - 1), MinH = h * rows + 4f * (rows - 1), What = string.Join("|", t) };
                e.MaxW = e.MinW; e.MaxH = e.MinH;
                e.Apply(options);
                GUILayoutUtility.Now.Entries.Add(e);
                r = new Rect(0f, 0f, 1f, 1f);
            }
            else r = GUILayoutUtility.GetRect(GUIContent.none, s, options);
            for (int k = 0; k < t.Length; k++)
            {
                float cw = (r.width - 4f * (across - 1)) / across, ch = (r.height - 4f * (rows - 1)) / rows;
                if (GUI.Press(new Rect(r.x + k % across * (cw + 4f), r.y + k / across * (ch + 4f), cw, ch), k == at, new GUIContent(t[k]), s, "tab")) at = k;
            }
            return at;
        }

        public static void Space(float s) => GUILayoutUtility.Space(s, 0);
        public static void FlexibleSpace() => GUILayoutUtility.Space(0f, 10000);
        public static void BeginHorizontal(params GUILayoutOption[] o) => BeginHorizontal(GUIStyle.none, o);
        public static void BeginHorizontal(GUIStyle s, params GUILayoutOption[] o) => Begin("row", false, s, o);
        public static void EndHorizontal() => GUILayoutUtility.EndGroup("row");
        public static void BeginHorizontal(GUIContent c, GUIStyle s, params GUILayoutOption[] o) => BeginHorizontal(s, o);
        public static void BeginVertical(GUIContent c, GUIStyle s, params GUILayoutOption[] o) => BeginVertical(s, o);
        public static void BeginVertical(params GUILayoutOption[] o) => BeginVertical(GUIStyle.none, o);
        public static void BeginVertical(GUIStyle s, params GUILayoutOption[] o) => Begin("column", true, s, o);
        public static void EndVertical() => GUILayoutUtility.EndGroup("column");
        private static void Begin(string kind, bool vertical, GUIStyle s, GUILayoutOption[] o)
        {
            var g = GUILayoutUtility.BeginGroup(kind, vertical, s, o);
            if (s != GUIStyle.none) GUI.Box(g.Rect, GUIContent.none, s);
        }

        public static void BeginArea(Rect r)
        {
            GUILayoutUtility.BeginArea(r);
            GUI.Push(r, Vector2.zero, "area");
        }
        public static void EndArea() { GUILayoutUtility.EndGroup("area"); GUI.Pop("area"); }

        public static Vector2 BeginScrollView(Vector2 at, params GUILayoutOption[] o) => BeginScrollView(at, false, false, o);
        public static Vector2 BeginScrollView(Vector2 at, bool h, bool v, params GUILayoutOption[] o)
        {
            var g = GUILayoutUtility.BeginGroup("scroll view", true, GUI.skin.scrollView, o);
            var ev = Event.current;
            if (ev.type == EventType.ScrollWheel && g.Rect.Contains(ev.mousePosition)) { at.y += ev.delta.y * 20f; ev.Use(); }
            if (ev.type != EventType.Layout) at.y = Mathf.Clamp(at.y, 0f, Mathf.Max(0f, g.ContentHeight - g.Rect.height));
            GUI.Push(g.Rect, at, "scroll view");
            GuiLogScroll(g, at);
            return at;
        }
        public static readonly List<Rect> Scrolls = new List<Rect>();
        private static void GuiLogScroll(LayoutGroup g, Vector2 at) { if (Event.current.type == EventType.Repaint && g.ContentHeight > g.Rect.height) Scrolls.Add(GUI.Clip); }
        public static void EndScrollView()
        {
            GUILayoutUtility.EndGroup("scroll view");
            GUI.Pop("scroll view");
        }
    }
}
