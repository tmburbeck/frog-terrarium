using System;
using System.Collections.Generic;

namespace FrogTerrarium.Simulation
{
    /// <summary>The little pictures on the menu buttons.</summary>
    public enum UiIcon
    {
        Select, Raise, Lower, Smooth, Soil, Moss, Sand, Rock,
        Heater, Mister, Feeder, Controller, Frog, Crickets, Remove, Build, Walk,
        Undo, Redo, Ground, Heat, Humidity,
        Save, Load, Menu, Frogs, Health, Species,
        Pause, Coin, Star, Visitors, Research, Album, Requests, Mastery,
        Settings, Files, NewGame, Stats, SpeedTest,
        Warning, Critical, Info, Done,
        Sleep, Stress, Play,
        Quit,
    }

    /// <summary>
    /// Button pictures drawn from simple shapes (circles, rounded boxes, lines and outlines), each
    /// shape filled with its own colour and edged in dark ink like a sticker, so they read well on
    /// both the paper and the dark menu styles. Made in code: nothing to licence.
    /// </summary>
    public static class UiIcons
    {
        public static readonly int Count = Enum.GetValues(typeof(UiIcon)).Length;

        /// <summary>The ink the outlines are drawn in.</summary>
        public static readonly Rgba Ink = Rgba.Hex(0x3B2814);

        // Colours, a cosy naturalist's set.
        private static readonly Rgba Earth = Rgba.Hex(0x8A6A3A), Leaf = Rgba.Hex(0x6FBF4A), LeafDark = Rgba.Hex(0x4F9A35),
            Belly = Rgba.Hex(0xD6EDA8), Amber = Rgba.Hex(0xE8A33A), Water = Rgba.Hex(0x5AA0D6), WaterLight = Rgba.Hex(0x8FD3FF),
            Red = Rgba.Hex(0xE0603A), Heart = Rgba.Hex(0xE05A5A), Gold = Rgba.Hex(0xF2C94C), GoldDark = Rgba.Hex(0xD9A62E),
            Stone = Rgba.Hex(0xA9B0B6), StoneDark = Rgba.Hex(0x7E858C), Paper = Rgba.Hex(0xFFF6DE), Wood = Rgba.Hex(0xA8743C),
            Brick = Rgba.Hex(0xC96A3A), BrickLight = Rgba.Hex(0xDB8A52), Slate = Rgba.Hex(0x4A5560), Teal = Rgba.Hex(0x7FE6DA),
            Skin = Rgba.Hex(0xF2C9A0), Blue = Rgba.Hex(0x5A7FD6), Folder = Rgba.Hex(0xE8B85A), White = Rgba.Hex(0xFFFFFF);

        /// <summary>Draws an icon <paramref name="size"/> pixels square (draw it big, show it small, for crisp edges).</summary>
        public static UiImage Draw(UiIcon icon, int size)
        {
            var c = new Canvas();
            Build(c, icon);
            return c.Render(size);
        }

        private static void Build(Canvas c, UiIcon icon)
        {
            switch (icon)
            {
                case UiIcon.Select:
                    c.Shape(White).Poly(0.28f, 0.1f, 0.28f, 0.8f, 0.44f, 0.65f, 0.57f, 0.9f, 0.69f, 0.84f, 0.56f, 0.6f, 0.78f, 0.58f);
                    break;
                case UiIcon.Raise:
                    c.Shape(Earth).Poly(0.06f, 0.9f, 0.34f, 0.52f, 0.5f, 0.64f, 0.66f, 0.46f, 0.94f, 0.9f);
                    c.Shape(Leaf).Line(0.5f, 0.44f, 0.5f, 0.2f, 0.06f).Poly(0.3f, 0.26f, 0.5f, 0.05f, 0.7f, 0.26f);
                    break;
                case UiIcon.Lower:
                    c.Shape(Earth).Poly(0.06f, 0.56f, 0.3f, 0.56f, 0.4f, 0.76f, 0.6f, 0.76f, 0.7f, 0.56f, 0.94f, 0.56f, 0.94f, 0.92f, 0.06f, 0.92f);
                    c.Shape(Amber).Line(0.5f, 0.06f, 0.5f, 0.32f, 0.06f).Poly(0.3f, 0.3f, 0.7f, 0.3f, 0.5f, 0.52f);
                    break;
                case UiIcon.Smooth:
                    c.Shape(Earth).Box(0.06f, 0.66f, 0.94f, 0.92f, 0.04f);
                    c.Shape(Wood).Line(0.6f, 0.26f, 0.82f, 0.1f, 0.06f);
                    c.Shape(Stone).Poly(0.14f, 0.56f, 0.8f, 0.56f, 0.66f, 0.3f, 0.3f, 0.3f);
                    break;
                case UiIcon.Soil: Swatch(c, Rgba.Hex(0x6B4A2B), Rgba.Hex(0x8C6A45)); break;
                case UiIcon.Moss: Swatch(c, Rgba.Hex(0x5E9E3C), Rgba.Hex(0x8CCB5E)); break;
                case UiIcon.Sand: Swatch(c, Rgba.Hex(0xE2CC94), Rgba.Hex(0xC9AE6E)); break;
                case UiIcon.Rock: Swatch(c, Rgba.Hex(0x8A8D91), Rgba.Hex(0x6A6D71)); break;
                case UiIcon.Heater:
                    c.Shape(Red).Box(0.26f, 0.08f, 0.74f, 0.92f, 0.12f);
                    c.Shape(Rgba.Hex(0xFFD2B8), false).Line(0.38f, 0.32f, 0.62f, 0.32f, 0.04f).Line(0.38f, 0.5f, 0.62f, 0.5f, 0.04f).Line(0.38f, 0.68f, 0.62f, 0.68f, 0.04f);
                    break;
                case UiIcon.Mister:
                    c.Shape(Stone).Box(0.42f, 0.3f, 0.58f, 0.46f, 0.03f);
                    c.Shape(Water).Box(0.32f, 0.44f, 0.68f, 0.92f, 0.1f);
                    c.Shape(WaterLight).Circle(0.22f, 0.22f, 0.07f).Circle(0.5f, 0.12f, 0.07f).Circle(0.78f, 0.22f, 0.07f);
                    break;
                case UiIcon.Feeder:
                    c.Shape(Earth).Box(0.42f, 0.58f, 0.58f, 0.92f, 0.03f);
                    c.Shape(Rgba.Hex(0xC99A52)).Poly(0.14f, 0.12f, 0.86f, 0.12f, 0.68f, 0.62f, 0.32f, 0.62f);
                    c.Shape(Ink, false).Circle(0.44f, 0.32f, 0.06f).Circle(0.58f, 0.4f, 0.05f);
                    break;
                case UiIcon.Controller:
                    c.Shape(Slate).Box(0.1f, 0.18f, 0.9f, 0.84f, 0.12f);
                    c.Shape(Teal).Box(0.22f, 0.3f, 0.78f, 0.54f, 0.04f);
                    c.Shape(Leaf, false).Circle(0.32f, 0.7f, 0.07f);
                    c.Shape(Amber, false).Circle(0.52f, 0.7f, 0.07f);
                    break;
                case UiIcon.Frog: Frog(c, 0f, 0f, 1f); break;
                case UiIcon.Frogs:
                    Frog(c, 0.34f, 0.02f, 0.62f);
                    Frog(c, 0.02f, 0.36f, 0.62f);
                    break;
                case UiIcon.Crickets:
                    c.Shape(Rgba.Hex(0x5E3B19), false).Line(0.36f, 0.6f, 0.2f, 0.86f, 0.035f).Line(0.6f, 0.6f, 0.74f, 0.86f, 0.035f)
                        .Line(0.46f, 0.46f, 0.18f, 0.22f, 0.04f).Line(0.86f, 0.44f, 0.96f, 0.14f, 0.02f);
                    c.Shape(Earth).Box(0.2f, 0.4f, 0.78f, 0.64f, 0.12f).Circle(0.8f, 0.5f, 0.1f);
                    break;
                case UiIcon.Remove:
                    c.Shape(Stone).Poly(0.26f, 0.32f, 0.74f, 0.32f, 0.68f, 0.92f, 0.32f, 0.92f);
                    c.Shape(StoneDark).Box(0.16f, 0.2f, 0.84f, 0.32f, 0.04f).Box(0.4f, 0.1f, 0.6f, 0.22f, 0.03f);
                    break;
                case UiIcon.Build:
                    c.Shape(Brick).Box(0.08f, 0.56f, 0.48f, 0.88f, 0.04f);
                    c.Shape(Brick).Box(0.52f, 0.56f, 0.92f, 0.88f, 0.04f);
                    c.Shape(BrickLight).Box(0.3f, 0.2f, 0.7f, 0.52f, 0.04f);
                    break;
                case UiIcon.Walk:
                    c.Shape(Rgba.Hex(0x5E3B19)).Line(0.5f, 0.6f, 0.36f, 0.9f, 0.065f).Line(0.5f, 0.6f, 0.66f, 0.9f, 0.065f);
                    c.Shape(Leaf).Line(0.5f, 0.36f, 0.5f, 0.6f, 0.12f).Line(0.5f, 0.4f, 0.28f, 0.56f, 0.055f).Line(0.5f, 0.4f, 0.74f, 0.5f, 0.055f);
                    c.Shape(Skin).Circle(0.5f, 0.18f, 0.12f);
                    break;
                case UiIcon.Undo:
                case UiIcon.Redo:
                    if (icon == UiIcon.Redo) c.MirrorX = true;
                    c.Shape(Water).Arc(0.56f, 0.56f, 0.28f, 0.07f, -170f, 70f).Poly(0.1f, 0.46f, 0.46f, 0.46f, 0.28f, 0.74f);
                    break;
                case UiIcon.Ground:
                    c.Shape(Earth).Box(0.1f, 0.48f, 0.9f, 0.88f, 0.06f);
                    c.Shape(Leaf).Box(0.1f, 0.3f, 0.9f, 0.5f, 0.06f);
                    break;
                case UiIcon.Heat:
                    c.Shape(White).Line(0.5f, 0.14f, 0.5f, 0.62f, 0.11f);
                    c.Shape(Heart).Circle(0.5f, 0.74f, 0.17f).Line(0.5f, 0.36f, 0.5f, 0.7f, 0.05f);
                    break;
                case UiIcon.Humidity:
                    c.Shape(Water).Circle(0.5f, 0.62f, 0.27f).Poly(0.25f, 0.54f, 0.75f, 0.54f, 0.5f, 0.06f);
                    c.Shape(WaterLight, false).Circle(0.4f, 0.64f, 0.07f);
                    break;
                case UiIcon.Save:
                    c.Shape(Blue).Box(0.14f, 0.14f, 0.86f, 0.86f, 0.08f);
                    c.Shape(Paper).Box(0.27f, 0.52f, 0.73f, 0.86f, 0.02f);
                    c.Shape(Stone).Box(0.32f, 0.14f, 0.66f, 0.36f, 0.02f);
                    break;
                case UiIcon.Load:
                case UiIcon.Files:
                    if (icon == UiIcon.Files)
                    {
                        c.Shape(Paper).Poly(0.22f, 0.08f, 0.62f, 0.08f, 0.8f, 0.26f, 0.8f, 0.92f, 0.22f, 0.92f);
                        c.Shape(StoneDark, false).Line(0.34f, 0.46f, 0.68f, 0.46f, 0.03f).Line(0.34f, 0.6f, 0.68f, 0.6f, 0.03f).Line(0.34f, 0.74f, 0.6f, 0.74f, 0.03f);
                    }
                    else c.Shape(Folder).Box(0.08f, 0.3f, 0.92f, 0.84f, 0.06f).Box(0.08f, 0.2f, 0.46f, 0.36f, 0.05f);
                    break;
                case UiIcon.Menu:
                    c.Shape(Wood).Line(0.2f, 0.28f, 0.8f, 0.28f, 0.07f);
                    c.Shape(Wood).Line(0.2f, 0.5f, 0.8f, 0.5f, 0.07f);
                    c.Shape(Wood).Line(0.2f, 0.72f, 0.8f, 0.72f, 0.07f);
                    break;
                case UiIcon.Health:
                    c.Shape(Heart).Circle(0.32f, 0.38f, 0.2f).Circle(0.68f, 0.38f, 0.2f).Poly(0.13f, 0.46f, 0.87f, 0.46f, 0.5f, 0.9f);
                    break;
                case UiIcon.Species:
                    c.Shape(LeafDark).Box(0.14f, 0.1f, 0.86f, 0.9f, 0.06f);
                    c.Shape(Paper, false).Box(0.24f, 0.12f, 0.3f, 0.88f, 0f);
                    c.Shape(Belly).Circle(0.58f, 0.46f, 0.16f);
                    break;
                case UiIcon.Pause:
                    c.Shape(Wood).Box(0.26f, 0.18f, 0.42f, 0.82f, 0.04f);
                    c.Shape(Wood).Box(0.58f, 0.18f, 0.74f, 0.82f, 0.04f);
                    break;
                case UiIcon.Coin:
                    c.Shape(Gold).Circle(0.5f, 0.5f, 0.38f);
                    c.Shape(GoldDark, false).Circle(0.5f, 0.5f, 0.24f);
                    c.Shape(Gold, false).Circle(0.5f, 0.5f, 0.16f);
                    break;
                case UiIcon.Star:
                {
                    var pts = new float[20];
                    for (int k = 0; k < 10; k++)
                    {
                        double a = -Math.PI / 2 + k * Math.PI / 5;
                        float r = k % 2 == 0 ? 0.44f : 0.19f;
                        pts[2 * k] = 0.5f + r * (float)Math.Cos(a);
                        pts[2 * k + 1] = 0.54f + r * (float)Math.Sin(a);
                    }
                    c.Shape(Gold).Poly(pts);
                    break;
                }
                case UiIcon.Visitors:
                    c.Shape(Water).Circle(0.68f, 0.3f, 0.12f).Box(0.5f, 0.48f, 0.88f, 0.86f, 0.16f);
                    c.Shape(Amber).Circle(0.36f, 0.34f, 0.14f).Box(0.12f, 0.54f, 0.6f, 0.92f, 0.18f);
                    break;
                case UiIcon.Research:
                    c.Shape(WaterLight).Poly(0.38f, 0.1f, 0.62f, 0.1f, 0.62f, 0.38f, 0.88f, 0.88f, 0.12f, 0.88f, 0.38f, 0.38f);
                    c.Shape(Leaf, false).Poly(0.27f, 0.6f, 0.73f, 0.6f, 0.84f, 0.84f, 0.16f, 0.84f);
                    break;
                case UiIcon.Album:
                    c.Shape(Slate).Box(0.08f, 0.28f, 0.92f, 0.84f, 0.08f).Box(0.3f, 0.18f, 0.56f, 0.32f, 0.03f);
                    c.Shape(WaterLight).Circle(0.5f, 0.56f, 0.17f);
                    break;
                case UiIcon.Requests:
                    c.Shape(Paper).Box(0.08f, 0.24f, 0.92f, 0.78f, 0.05f);
                    c.Shape(Rgba.Hex(0xE9D7AE)).Poly(0.1f, 0.26f, 0.9f, 0.26f, 0.5f, 0.56f);
                    break;
                case UiIcon.Mastery:
                    c.Shape(GoldDark).Box(0.44f, 0.54f, 0.56f, 0.74f, 0f).Box(0.28f, 0.72f, 0.72f, 0.88f, 0.03f);
                    c.Shape(Gold).Poly(0.22f, 0.12f, 0.78f, 0.12f, 0.66f, 0.56f, 0.34f, 0.56f);
                    break;
                case UiIcon.Settings:
                {
                    var s = c.Shape(StoneDark).Circle(0.5f, 0.5f, 0.27f);
                    for (int k = 0; k < 8; k++)
                    {
                        double a = k * Math.PI / 4;
                        s.Circle(0.5f + 0.32f * (float)Math.Cos(a), 0.5f + 0.32f * (float)Math.Sin(a), 0.09f);
                    }
                    c.Shape(Stone, false).Circle(0.5f, 0.5f, 0.11f);
                    break;
                }
                case UiIcon.NewGame:
                    c.Shape(LeafDark).Line(0.5f, 0.88f, 0.5f, 0.42f, 0.05f);
                    c.Shape(Leaf).Circle(0.34f, 0.36f, 0.16f).Circle(0.66f, 0.28f, 0.18f);
                    c.Shape(Earth).Box(0.24f, 0.78f, 0.76f, 0.92f, 0.04f);
                    break;
                case UiIcon.Stats:
                    c.Shape(Water).Box(0.12f, 0.5f, 0.3f, 0.88f, 0.03f);
                    c.Shape(Leaf).Box(0.41f, 0.26f, 0.59f, 0.88f, 0.03f);
                    c.Shape(Amber).Box(0.7f, 0.4f, 0.88f, 0.88f, 0.03f);
                    break;
                case UiIcon.Warning:
                    c.Shape(Amber).Poly(0.5f, 0.08f, 0.94f, 0.88f, 0.06f, 0.88f);
                    c.Shape(Ink, false).Line(0.5f, 0.36f, 0.5f, 0.6f, 0.055f).Circle(0.5f, 0.74f, 0.06f);
                    break;
                case UiIcon.Critical:
                    c.Shape(Heart).Circle(0.5f, 0.5f, 0.4f);
                    c.Shape(White, false).Line(0.5f, 0.28f, 0.5f, 0.54f, 0.06f).Circle(0.5f, 0.7f, 0.065f);
                    break;
                case UiIcon.Info:
                    c.Shape(Water).Circle(0.5f, 0.5f, 0.4f);
                    c.Shape(White, false).Line(0.5f, 0.46f, 0.5f, 0.72f, 0.06f).Circle(0.5f, 0.3f, 0.065f);
                    break;
                case UiIcon.Done:
                    c.Shape(Leaf).Circle(0.5f, 0.5f, 0.4f);
                    c.Shape(White, false).Line(0.3f, 0.52f, 0.44f, 0.66f, 0.06f).Line(0.44f, 0.66f, 0.72f, 0.36f, 0.06f);
                    break;
                case UiIcon.Sleep:
                    // A crescent moon (a full moon with a bite taken out by the sky) and a small "z".
                    c.Shape(Gold).Circle(0.44f, 0.56f, 0.32f);
                    c.Shape(Paper, false).Circle(0.62f, 0.44f, 0.26f);
                    c.Shape(Blue, false).Line(0.66f, 0.14f, 0.86f, 0.14f, 0.035f).Line(0.86f, 0.14f, 0.66f, 0.34f, 0.035f).Line(0.66f, 0.34f, 0.86f, 0.34f, 0.035f);
                    break;
                case UiIcon.Stress:
                    // A jagged lightning bolt.
                    c.Shape(Amber).Poly(0.58f, 0.06f, 0.24f, 0.54f, 0.46f, 0.54f, 0.36f, 0.94f, 0.78f, 0.4f, 0.54f, 0.4f, 0.66f, 0.06f);
                    break;
                case UiIcon.Play:
                    // A beach ball.
                    c.Shape(White).Circle(0.5f, 0.5f, 0.38f);
                    c.Shape(Red, false).Poly(0.5f, 0.5f, 0.5f, 0.12f, 0.2f, 0.28f);
                    c.Shape(Blue, false).Poly(0.5f, 0.5f, 0.86f, 0.62f, 0.62f, 0.86f);
                    c.Shape(Gold, false).Poly(0.5f, 0.5f, 0.14f, 0.64f, 0.34f, 0.86f);
                    c.Shape(Ink, false).Circle(0.5f, 0.5f, 0.05f);
                    break;
                case UiIcon.Quit:
                    // An open doorway with an arrow going out of it.
                    c.Shape(Wood).Box(0.1f, 0.1f, 0.56f, 0.9f, 0.05f);
                    c.Shape(Paper, false).Box(0.2f, 0.2f, 0.48f, 0.82f, 0.02f);
                    c.Shape(Red).Line(0.36f, 0.5f, 0.64f, 0.5f, 0.07f).Poly(0.62f, 0.26f, 0.94f, 0.5f, 0.62f, 0.74f);
                    break;
                case UiIcon.SpeedTest:
                    c.Shape(Stone).Box(0.42f, 0.06f, 0.58f, 0.18f, 0.02f);
                    c.Shape(Paper).Circle(0.5f, 0.56f, 0.36f);
                    c.Shape(Heart, false).Line(0.5f, 0.56f, 0.68f, 0.38f, 0.04f);
                    break;
            }
        }

        private static void Swatch(Canvas c, Rgba fill, Rgba speck)
        {
            c.Shape(fill).Box(0.12f, 0.12f, 0.88f, 0.88f, 0.2f);
            c.Shape(speck, false).Circle(0.34f, 0.36f, 0.07f).Circle(0.64f, 0.56f, 0.08f).Circle(0.4f, 0.7f, 0.05f);
        }

        // A frog face and body, at (ox, oy) scaled by s (1 fills the icon).
        private static void Frog(Canvas c, float ox, float oy, float s)
        {
            float X(float x) => ox + x * s;
            float Y(float y) => oy + y * s;
            c.Shape(Leaf).Box(X(0.1f), Y(0.42f), X(0.9f), Y(0.9f), 0.22f * s).Circle(X(0.3f), Y(0.36f), 0.15f * s).Circle(X(0.7f), Y(0.36f), 0.15f * s);
            c.Shape(Belly, false).Box(X(0.32f), Y(0.64f), X(0.68f), Y(0.84f), 0.09f * s);
            c.Shape(Ink, false).Circle(X(0.3f), Y(0.36f), 0.065f * s).Circle(X(0.7f), Y(0.36f), 0.065f * s);
        }

        /// <summary>A list of shapes, painted in order; each is the union of its parts, filled and optionally inked round the edge.</summary>
        internal sealed class Canvas
        {
            public bool MirrorX;
            private readonly List<Shape> _shapes = new List<Shape>();

            public Shape Shape(Rgba fill, bool outline = true)
            {
                var s = new Shape { Fill = fill, Outline = outline };
                _shapes.Add(s);
                return s;
            }

            /// <summary>Paints it <paramref name="size"/> pixels square; the ink edge is <paramref name="inkShare"/> of the size (at least 1.2 px).</summary>
            public UiImage Render(int size, float inkShare = 0.05f) => Render(size, size, inkShare);

            /// <summary>Paints it <paramref name="width"/> by <paramref name="height"/> pixels; shapes are placed in units of the height (so x runs from 0 to width / height).</summary>
            public UiImage Render(int width, int height, float inkShare)
            {
                var img = new UiImage(width, height);
                int size = height;
                float ink = Math.Max(1.2f, size * inkShare);
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                    if (MirrorX) u = (float)width / size - u;
                    var col = new Rgba(0f, 0f, 0f, 0f);
                    foreach (var s in _shapes)
                    {
                        float d = s.Distance(u, v) * size; // in pixels
                        if (s.Outline)
                        {
                            float a = Cover(d - ink);
                            if (a > 0f) col = Rgba.Over(Ink.WithAlpha(Ink.A * a), col);
                        }
                        float f = Cover(d);
                        if (f > 0f) col = Rgba.Over(s.Fill.WithAlpha(s.Fill.A * f), col);
                    }
                    img.Set(x, y, col);
                }
                return img;
            }

            private static float Cover(float d) => d <= -0.5f ? 1f : d >= 0.5f ? 0f : 0.5f - d;
        }

        internal delegate float Sdf(float x, float y);

        internal sealed class Shape
        {
            public Rgba Fill;
            public bool Outline;
            private readonly List<Sdf> _parts = new List<Sdf>();

            public float Distance(float x, float y)
            {
                float d = float.MaxValue;
                foreach (var p in _parts) d = Math.Min(d, p(x, y));
                return d;
            }

            public Shape Circle(float cx, float cy, float r)
            {
                _parts.Add((x, y) => Len(x - cx, y - cy) - r);
                return this;
            }

            public Shape Box(float x0, float y0, float x1, float y1, float r)
            {
                _parts.Add((x, y) =>
                {
                    float hx = (x1 - x0) * 0.5f - r, hy = (y1 - y0) * 0.5f - r;
                    float qx = Math.Abs(x - (x0 + x1) * 0.5f) - hx, qy = Math.Abs(y - (y0 + y1) * 0.5f) - hy;
                    return Len(Math.Max(qx, 0f), Math.Max(qy, 0f)) + Math.Min(Math.Max(qx, qy), 0f) - r;
                });
                return this;
            }

            public Shape Line(float ax, float ay, float bx, float by, float r)
            {
                _parts.Add((x, y) => Segment(x, y, ax, ay, bx, by) - r);
                return this;
            }

            /// <summary>Part of a ring from angle <paramref name="a0"/> to <paramref name="a1"/> (degrees, clockwise on screen from the right).</summary>
            public Shape Arc(float cx, float cy, float r, float thick, float a0, float a1)
            {
                float s0 = a0 * (float)Math.PI / 180f, s1 = a1 * (float)Math.PI / 180f;
                float ex0 = cx + r * (float)Math.Cos(s0), ey0 = cy + r * (float)Math.Sin(s0);
                float ex1 = cx + r * (float)Math.Cos(s1), ey1 = cy + r * (float)Math.Sin(s1);
                _parts.Add((x, y) =>
                {
                    float a = (float)Math.Atan2(y - cy, x - cx);
                    while (a < s0) a += 2f * (float)Math.PI;
                    bool inside = a <= s1;
                    float d = inside ? Math.Abs(Len(x - cx, y - cy) - r) : Math.Min(Len(x - ex0, y - ey0), Len(x - ex1, y - ey1));
                    return d - thick;
                });
                return this;
            }

            /// <summary>A filled polygon from x, y pairs (any simple outline, not only convex ones).</summary>
            public Shape Poly(params float[] xy)
            {
                int n = xy.Length / 2;
                _parts.Add((x, y) =>
                {
                    float d = float.MaxValue;
                    bool inside = false;
                    for (int i = 0, j = n - 1; i < n; j = i, i++)
                    {
                        float xi = xy[2 * i], yi = xy[2 * i + 1], xj = xy[2 * j], yj = xy[2 * j + 1];
                        d = Math.Min(d, Segment(x, y, xi, yi, xj, yj));
                        if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
                    }
                    return inside ? -d : d;
                });
                return this;
            }

            private static float Segment(float px, float py, float ax, float ay, float bx, float by)
            {
                float dx = bx - ax, dy = by - ay;
                float len2 = dx * dx + dy * dy;
                float t = len2 > 0f ? ((px - ax) * dx + (py - ay) * dy) / len2 : 0f;
                t = t < 0f ? 0f : t > 1f ? 1f : t;
                return Len(px - ax - dx * t, py - ay - dy * t);
            }

            private static float Len(float x, float y) => (float)Math.Sqrt(x * x + y * y);
        }
    }
}
