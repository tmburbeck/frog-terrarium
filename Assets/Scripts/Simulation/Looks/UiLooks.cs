using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>A colour with see-through-ness: red, green, blue and alpha, each from 0 to 1 (sRGB).</summary>
    public struct Rgba
    {
        public float R, G, B, A;
        public Rgba(float r, float g, float b, float a = 1f) { R = r; G = g; B = b; A = a; }

        /// <summary>From a web-style number, such as 0x7FCF5A for a leaf green.</summary>
        public static Rgba Hex(uint rgb, float a = 1f) =>
            new Rgba(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, a);

        public Rgba WithAlpha(float a) => new Rgba(R, G, B, a);

        public static Rgba Lerp(Rgba a, Rgba b, float t) =>
            new Rgba(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t);

        /// <summary>Paints <paramref name="top"/> over <paramref name="under"/>, as layers of glass would look.</summary>
        public static Rgba Over(Rgba top, Rgba under)
        {
            float a = top.A + under.A * (1f - top.A);
            if (a <= 0f) return new Rgba(0f, 0f, 0f, 0f);
            float k = under.A * (1f - top.A);
            return new Rgba((top.R * top.A + under.R * k) / a, (top.G * top.A + under.G * k) / a, (top.B * top.A + under.B * k) / a, a);
        }
    }

    /// <summary>The look of the menus, picked in Settings.</summary>
    public enum UiTheme
    {
        /// <summary>Dark see-through green glass with rounded corners: the tank shows through.</summary>
        MossGlass = 0,
        /// <summary>Warm paper and wood with chunky buttons, like a naturalist's notebook.</summary>
        FieldJournal = 1,
        /// <summary>Sleek dark panels with teal edges, like a control room.</summary>
        LabConsole = 2,
    }

    /// <summary>Every colour and corner size one menu style uses.</summary>
    public sealed class UiPalette
    {
        public string Name;
        /// <summary>Panel fill (top and bottom of a soft gradient), its edge line, a thin shine just inside the top, and the shadow under it.</summary>
        public Rgba PanelTop, PanelBottom, PanelEdge, PanelShine, Shadow;
        /// <summary>Normal writing, quieter writing, window titles, money.</summary>
        public Rgba Text, Muted, Title, Money;
        /// <summary>Buttons: resting, under the mouse, pressed, their edge, and the lip under them (Field journal's chunky look).</summary>
        public Rgba Button, ButtonBottom, ButtonHover, ButtonPressed, ButtonEdge, ButtonLip;
        /// <summary>A button that is switched on (the chosen tool, the game speed...), and its writing.</summary>
        public Rgba OnTop, OnBottom, OnHover, OnEdge, OnText;
        /// <summary>Slider and bar tracks, text boxes and the lines between groups.</summary>
        public Rgba Track, Field, FieldEdge, Separator;
        /// <summary>The window title strip (drawn over the top of a panel) and the slider knob.</summary>
        public Rgba TitleStrip, Knob;
        public float PanelRadius, ButtonRadius, EdgeWidth, ButtonLipHeight, ShadowSize;
        /// <summary>Whether titles use the rounder display font (else the bold body font, in capitals).</summary>
        public bool RoundTitles;

        public static readonly int Count = 3;

        public static string NameOf(UiTheme t) => For(t, false).Name;

        /// <summary>The palette for a style. High contrast keeps the shapes but makes the panels solid and the writing white.</summary>
        public static UiPalette For(UiTheme theme, bool highContrast)
        {
            UiPalette p;
            switch (theme)
            {
                case UiTheme.FieldJournal: p = Journal(); break;
                case UiTheme.LabConsole: p = Lab(); break;
                default: p = Moss(); break;
            }
            if (highContrast) MakeHighContrast(p);
            return p;
        }

        private static UiPalette Moss() => new UiPalette
        {
            Name = "Moss glass",
            PanelTop = Rgba.Hex(0x1C3324, 0.84f), PanelBottom = Rgba.Hex(0x142619, 0.84f),
            PanelEdge = Rgba.Hex(0xA0DC96, 0.30f), PanelShine = Rgba.Hex(0xFFFFFF, 0.10f), Shadow = Rgba.Hex(0x000000, 0.40f),
            Text = Rgba.Hex(0xEEF6E8), Muted = Rgba.Hex(0xA9C3A2), Title = Rgba.Hex(0xF4FFE9), Money = Rgba.Hex(0xFFD76A),
            Button = Rgba.Hex(0xFFFFFF, 0.09f), ButtonBottom = Rgba.Hex(0xFFFFFF, 0.05f), ButtonHover = Rgba.Hex(0xFFFFFF, 0.17f),
            ButtonPressed = Rgba.Hex(0x000000, 0.22f), ButtonEdge = Rgba.Hex(0xFFFFFF, 0.13f), ButtonLip = Rgba.Hex(0x000000, 0f),
            OnTop = Rgba.Hex(0x86D460), OnBottom = Rgba.Hex(0x4F9A35), OnHover = Rgba.Hex(0x98E072), OnEdge = Rgba.Hex(0xB6F08F), OnText = Rgba.Hex(0x0F2410),
            Track = Rgba.Hex(0x000000, 0.35f), Field = Rgba.Hex(0x000000, 0.30f), FieldEdge = Rgba.Hex(0xA0DC96, 0.30f), Separator = Rgba.Hex(0xFFFFFF, 0.10f),
            TitleStrip = Rgba.Hex(0xFFFFFF, 0.05f), Knob = Rgba.Hex(0xDFF5D2),
            PanelRadius = 14f, ButtonRadius = 8f, EdgeWidth = 1f, ButtonLipHeight = 0f, ShadowSize = 10f, RoundTitles = true,
        };

        private static UiPalette Journal() => new UiPalette
        {
            Name = "Field journal",
            PanelTop = Rgba.Hex(0xF3E7C9, 0.97f), PanelBottom = Rgba.Hex(0xE6D3A8, 0.97f),
            PanelEdge = Rgba.Hex(0x8A5A2B), PanelShine = Rgba.Hex(0xFFFFFF, 0.35f), Shadow = Rgba.Hex(0x2A1A08, 0.45f),
            Text = Rgba.Hex(0x3B2814), Muted = Rgba.Hex(0x76563A), Title = Rgba.Hex(0x3B2814), Money = Rgba.Hex(0x2F6A1E),
            Button = Rgba.Hex(0xFFF8E6), ButtonBottom = Rgba.Hex(0xEEDCB4), ButtonHover = Rgba.Hex(0xFFFFFF), ButtonPressed = Rgba.Hex(0xE2CC9A),
            ButtonEdge = Rgba.Hex(0xB08550), ButtonLip = Rgba.Hex(0xA37A45),
            OnTop = Rgba.Hex(0x8FD166), OnBottom = Rgba.Hex(0x5C9E3A), OnHover = Rgba.Hex(0x9EDC78), OnEdge = Rgba.Hex(0x3D7424), OnText = Rgba.Hex(0x14300B),
            Track = Rgba.Hex(0x5E3B19, 0.22f), Field = Rgba.Hex(0xFFFBEF), FieldEdge = Rgba.Hex(0xB08550), Separator = Rgba.Hex(0x8A5A2B, 0.35f),
            TitleStrip = Rgba.Hex(0x8A5A2B, 0.12f), Knob = Rgba.Hex(0x8A5A2B),
            PanelRadius = 11f, ButtonRadius = 7f, EdgeWidth = 2f, ButtonLipHeight = 3f, ShadowSize = 9f, RoundTitles = true,
        };

        private static UiPalette Lab() => new UiPalette
        {
            Name = "Lab console",
            PanelTop = Rgba.Hex(0x121A20, 0.90f), PanelBottom = Rgba.Hex(0x0D1317, 0.90f),
            PanelEdge = Rgba.Hex(0x5AD2C8, 0.50f), PanelShine = Rgba.Hex(0x5AD2C8, 0.10f), Shadow = Rgba.Hex(0x000000, 0.50f),
            Text = Rgba.Hex(0xE3F1F3), Muted = Rgba.Hex(0x8FB0B6), Title = Rgba.Hex(0x7FE6DA), Money = Rgba.Hex(0x7FE6DA),
            Button = Rgba.Hex(0x78C8D2, 0.09f), ButtonBottom = Rgba.Hex(0x78C8D2, 0.06f), ButtonHover = Rgba.Hex(0x78C8D2, 0.22f),
            ButtonPressed = Rgba.Hex(0x000000, 0.30f), ButtonEdge = Rgba.Hex(0x78C8D2, 0.28f), ButtonLip = Rgba.Hex(0x000000, 0f),
            OnTop = Rgba.Hex(0x3CC8B9, 0.92f), OnBottom = Rgba.Hex(0x2AA597, 0.92f), OnHover = Rgba.Hex(0x55D8CA), OnEdge = Rgba.Hex(0x9FF5EA), OnText = Rgba.Hex(0x061615),
            Track = Rgba.Hex(0xFFFFFF, 0.09f), Field = Rgba.Hex(0x000000, 0.35f), FieldEdge = Rgba.Hex(0x78C8D2, 0.35f), Separator = Rgba.Hex(0x78C8D2, 0.20f),
            TitleStrip = Rgba.Hex(0x3CC8B9, 0.10f), Knob = Rgba.Hex(0x9FF5EA),
            PanelRadius = 5f, ButtonRadius = 4f, EdgeWidth = 1f, ButtonLipHeight = 0f, ShadowSize = 9f, RoundTitles = false,
        };

        private static void MakeHighContrast(UiPalette p)
        {
            bool light = p.Text.R + p.Text.G + p.Text.B < 1.5f; // Field journal has dark writing on paper
            if (light)
            {
                p.PanelTop = p.PanelBottom = Rgba.Hex(0xFFF8E6);
                p.Text = p.Title = Rgba.Hex(0x000000);
                p.Muted = Rgba.Hex(0x2A1A08);
                p.PanelEdge = Rgba.Hex(0x000000);
            }
            else
            {
                p.PanelTop = p.PanelBottom = Rgba.Hex(0x080808, 0.97f);
                p.Text = p.Title = p.Muted = Rgba.Hex(0xFFFFFF);
                p.PanelEdge = Rgba.Hex(0xFFFFFF, 0.85f);
                p.Button = p.ButtonBottom = Rgba.Hex(0x262626);
                p.ButtonHover = Rgba.Hex(0x404040);
                p.ButtonEdge = Rgba.Hex(0xFFFFFF, 0.8f);
            }
            p.OnTop = p.OnBottom = Rgba.Hex(0xFFD400);
            p.OnHover = Rgba.Hex(0xFFE24D);
            p.OnEdge = Rgba.Hex(0x000000);
            p.OnText = Rgba.Hex(0x000000);
            p.EdgeWidth = 2f;
        }
    }

    /// <summary>How to draw one rounded box picture.</summary>
    public struct BoxLook
    {
        public Rgba Top, Bottom, Edge, Shine, Shadow, Lip;
        public float Radius, EdgeWidth, ShadowSize, ShadowDrop, LipHeight;
    }

    /// <summary>A small picture made in code: <see cref="Pixels"/> holds R, G, B, A for each pixel, rows from the top down.</summary>
    public sealed class UiImage
    {
        public readonly int Width, Height;
        public readonly float[] Pixels;
        /// <summary>For pictures that stretch (panels, buttons): how many pixels at each edge stay unstretched.</summary>
        public int Left, Right, Top, Bottom;
        /// <summary>How far the shadow and lip reach outside the box itself, so the menu can draw past its rectangle.</summary>
        public int OutLeft, OutRight, OutTop, OutBottom;

        public UiImage(int w, int h) { Width = w; Height = h; Pixels = new float[w * h * 4]; }

        public Rgba Get(int x, int y)
        {
            int i = (y * Width + x) * 4;
            return new Rgba(Pixels[i], Pixels[i + 1], Pixels[i + 2], Pixels[i + 3]);
        }

        public void Set(int x, int y, Rgba c)
        {
            int i = (y * Width + x) * 4;
            Pixels[i] = c.R; Pixels[i + 1] = c.G; Pixels[i + 2] = c.B; Pixels[i + 3] = c.A;
        }

        public void Blend(int x, int y, Rgba c) { if (c.A > 0f) Set(x, y, Rgba.Over(c, Get(x, y))); }
    }

    /// <summary>
    /// The pictures the menus are drawn with (panels, buttons, check boxes, slider knobs, the close
    /// cross), made from maths when the game starts, so there are no image files to licence.
    /// </summary>
    public static class UiShapes
    {
        /// <summary>
        /// A rounded box with a soft gradient, an edge line, a shine along the top, an optional lip under
        /// it and a soft shadow. Small, with fixed corners and a stretchy middle (nine-slice).
        /// </summary>
        public static UiImage Box(BoxLook look)
        {
            int r = (int)Math.Ceiling(look.Radius);
            int pad = (int)Math.Ceiling(look.ShadowSize);
            int lip = (int)Math.Ceiling(look.LipHeight);
            int drop = (int)Math.Ceiling(look.ShadowDrop);
            int core = 2 * (r + (int)Math.Ceiling(look.EdgeWidth) + 2) + 4;
            int w = core + 2 * pad, h = core + 2 * pad + lip + drop;
            var img = new UiImage(w, h);
            float x0 = pad, y0 = pad, x1 = pad + core, y1 = pad + core; // the box itself (y down)

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                var c = new Rgba(0f, 0f, 0f, 0f);
                float db = RoundRect(px, py, x0, y0, x1, y1, look.Radius);
                float cover = Cover(db);
                // The shadow only shows outside the box, so see-through panels keep their own colour.
                if (look.Shadow.A > 0f && pad > 0 && cover < 1f)
                {
                    float d = RoundRect(px, py, x0, y0 + drop + lip, x1, y1 + drop + lip, look.Radius + 1f);
                    float k = 1f - Smooth(-pad * 0.35f, pad, d);
                    c = look.Shadow.WithAlpha(look.Shadow.A * k * k * (1f - cover));
                }
                if (lip > 0)
                {
                    float d = RoundRect(px, py, x0, y0 + lip, x1, y1 + lip, look.Radius);
                    c = Rgba.Over(look.Lip.WithAlpha(look.Lip.A * Cover(d)), c);
                }
                if (cover > 0f)
                {
                    float t = (py - y0) / (y1 - y0);
                    var fill = Rgba.Lerp(look.Top, look.Bottom, t < 0f ? 0f : t > 1f ? 1f : t);
                    // A thin shine just inside the top edge, fading out down the sides.
                    if (look.Shine.A > 0f)
                    {
                        float inside = -db - look.EdgeWidth;
                        float near = 1f - Smooth(0f, 1.2f, Math.Abs(inside - 0.6f));
                        float top = 1f - Smooth(y0 + look.Radius * 0.3f, y0 + look.Radius + 1f, py);
                        fill = Rgba.Over(look.Shine.WithAlpha(look.Shine.A * near * top), fill);
                    }
                    if (look.EdgeWidth > 0f)
                    {
                        float e = 1f - Smooth(look.EdgeWidth - 0.5f, look.EdgeWidth + 0.5f, -db);
                        fill = Rgba.Over(look.Edge.WithAlpha(look.Edge.A * e), fill);
                    }
                    c = Rgba.Over(fill.WithAlpha(fill.A * cover), c);
                }
                img.Set(x, y, c);
            }
            // The shine fades out within the top corners, so the stretchy middle is plain.
            img.Left = img.Right = pad + r + 2;
            img.Top = pad + r + 2;
            img.Bottom = pad + lip + drop + r + 2;
            img.OutLeft = img.OutRight = img.OutTop = pad;
            img.OutBottom = pad + lip + drop;
            return img;
        }

        /// <summary>A pill-shaped track across the middle of a strip <paramref name="h"/> tall (for sliders), stretchy left to right.</summary>
        public static UiImage Track(int h, float thickness, Rgba fill, Rgba edge)
        {
            int w = h + 4;
            var img = new UiImage(w, h);
            float cy = h * 0.5f, rr = thickness * 0.5f;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float d = RoundRect(x + 0.5f, y + 0.5f, 1f, cy - rr, w - 1f, cy + rr, rr);
                var c = fill.WithAlpha(fill.A * Cover(d));
                float e = 1f - Smooth(0.5f, 1.5f, -d);
                c = Rgba.Over(edge.WithAlpha(edge.A * e * Cover(d)), c);
                img.Set(x, y, c);
            }
            img.Left = img.Right = (int)Math.Ceiling(rr) + 2;
            return img;
        }

        /// <summary>A round knob with a soft shadow and a rim.</summary>
        public static UiImage Knob(int size, Rgba fill, Rgba rim, Rgba shadow)
        {
            var img = new UiImage(size, size);
            float c0 = size * 0.5f, rad = size * 0.5f - 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float ds = Len(px - c0, py - c0 - 1f) - rad;
                var c = shadow.WithAlpha(shadow.A * (1f - Smooth(-1f, 2f, ds)));
                float d = Len(px - c0, py - c0) - rad;
                var body = Rgba.Lerp(fill, Rgba.Lerp(fill, new Rgba(0f, 0f, 0f, fill.A), 0.18f), (py - (c0 - rad)) / (2f * rad));
                float e = 1f - Smooth(1f, 2f, -d);
                body = Rgba.Over(rim.WithAlpha(rim.A * e), body);
                c = Rgba.Over(body.WithAlpha(body.A * Cover(d)), c);
                img.Set(x, y, c);
            }
            return img;
        }

        /// <summary>A tick for check boxes.</summary>
        public static UiImage Tick(int size, Rgba colour)
        {
            var img = new UiImage(size, size);
            float s = size;
            float ax = 0.22f * s, ay = 0.52f * s, bx = 0.42f * s, by = 0.72f * s, cx = 0.80f * s, cy = 0.28f * s, t = 0.075f * s;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = Math.Min(Segment(px, py, ax, ay, bx, by), Segment(px, py, bx, by, cx, cy)) - t;
                img.Set(x, y, colour.WithAlpha(colour.A * Cover(d)));
            }
            return img;
        }

        /// <summary>The close cross: two rounded strokes.</summary>
        public static UiImage Cross(int size, Rgba colour, float thickness)
        {
            var img = new UiImage(size, size);
            float a = size * 0.3f, b = size * 0.7f, t = thickness * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = Math.Min(Segment(px, py, a, a, b, b), Segment(px, py, a, b, b, a)) - t;
                img.Set(x, y, colour.WithAlpha(colour.A * Cover(d)));
            }
            return img;
        }

        /// <summary>A box picture for a palette: the panels, buttons and so on all come through here.</summary>
        public static BoxLook PanelLook(UiPalette p) => new BoxLook
        {
            Top = p.PanelTop, Bottom = p.PanelBottom, Edge = p.PanelEdge, Shine = p.PanelShine, Shadow = p.Shadow,
            Radius = p.PanelRadius, EdgeWidth = p.EdgeWidth + (p.ButtonLipHeight > 0f ? 1f : 0f), ShadowSize = p.ShadowSize, ShadowDrop = 3f,
        };

        public static BoxLook ButtonLook(UiPalette p, Rgba top, Rgba bottom, Rgba edge, bool lip) => new BoxLook
        {
            Top = top, Bottom = bottom, Edge = edge, Shine = new Rgba(1f, 1f, 1f, top.A > 0.5f ? 0.25f : 0.06f),
            Lip = p.ButtonLip, LipHeight = lip ? p.ButtonLipHeight : 0f, Radius = p.ButtonRadius, EdgeWidth = p.EdgeWidth,
        };

        // Signed distance from a point to a rounded rectangle (negative inside).
        private static float RoundRect(float px, float py, float x0, float y0, float x1, float y1, float r)
        {
            float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
            float hx = (x1 - x0) * 0.5f - r, hy = (y1 - y0) * 0.5f - r;
            float qx = Math.Abs(px - cx) - hx, qy = Math.Abs(py - cy) - hy;
            float ox = Math.Max(qx, 0f), oy = Math.Max(qy, 0f);
            return Len(ox, oy) + Math.Min(Math.Max(qx, qy), 0f) - r;
        }

        private static float Segment(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float t = ((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy);
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return Len(px - ax - dx * t, py - ay - dy * t);
        }

        private static float Len(float x, float y) => (float)Math.Sqrt(x * x + y * y);
        private static float Cover(float d) => d <= -0.5f ? 1f : d >= 0.5f ? 0f : 0.5f - d;

        private static float Smooth(float a, float b, float v)
        {
            float t = (v - a) / (b - a);
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return t * t * (3f - 2f * t);
        }
    }
}
