using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// The title screen's pictures and words, made from numbers like the icons (no image files):
    ///   the lily pad clock that stands in for the "O" in FROG, the green ribbon that carries
    ///   "TIME FOR", the funny lines under the name, the frog facts in the corner, and where the
    ///   camera sits (the tank up to the right, the room all round it) and how it flies in.
    /// Drawing only: nothing here changes the simulation.
    /// </summary>
    public static class TitleArt
    {
        /// <summary>Leaf greens for the logo, darkest to lightest, and the cream edge (sRGB).</summary>
        public static readonly Rgba DeepGreen = Rgba.Hex(0x24421F), Green = Rgba.Hex(0x4C8A33), Lime = Rgba.Hex(0x8CC63F),
            LightLime = Rgba.Hex(0xC4E67A), Cream = Rgba.Hex(0xFFF4DA);

        /// <summary>The lines under the name. The first is the one a new player sees first.</summary>
        public static readonly string[] Taglines =
        {
            "No more tears, only frog now.",
            "Now with 100% more frog.",
            "Hop responsibly.",
            "Warning: may contain tadpoles.",
            "Ribbit is a lifestyle.",
            "It's always frog o'clock somewhere.",
            "Now with a gazebo. The frogs insisted.",
            "Please don't bounce on the rope bridge.",
            "Round tank. Square frogs not included.",
            "Tall tanks for frogs with high hopes.",
            "Toad-ally not a waste of time.",
            "One small hop for frog.",
        };

        /// <summary>True things about frogs, shown one at a time in the corner.</summary>
        public static readonly string[] FrogFacts =
        {
            "A group of frogs is called an army.",
            "Frogs don't drink with their mouths. They soak water up through their skin.",
            "Glass frogs have see-through bellies. You can watch their hearts beat.",
            "Wood frogs can freeze solid in winter and thaw out, hopping, in spring.",
            "Frogs blink to swallow: their eyes sink down and help push food down.",
            "The smallest frog known is under 8 mm long. It fits on a fingernail.",
            "Some tree frogs glide from tree to tree on big webbed feet.",
            "A scared mossy frog curls into a ball and plays dead.",
            "Dart frogs raised in tanks aren't poisonous: the poison comes from wild food.",
            "Dart frog tadpoles ride to the water on a parent's back.",
            "Red-eyed tree frog eggs can hatch early to escape a hungry snake.",
            "Fire-bellied toads show their bright bellies to say: I taste awful.",
            "White's tree frogs are so good at being plump that people call them dumpy.",
        };

        /// <summary>Which line to show: the first on the very first run, then a different one each time.</summary>
        public static string Tagline(int runs) => Taglines[Math.Max(0, runs) % Taglines.Length];

        // ---------------------------------------------------------------- the camera

        /// <summary>Where the title camera sits for a tank of half size <paramref name="halfX"/> by <paramref name="halfZ"/> units.</summary>
        public struct Shot
        {
            public float Yaw, Pitch, Distance;
            /// <summary>How far the camera slides right and up (in distances), so the tank sits up to the right of the screen.</summary>
            public float ShiftX, ShiftY;
            /// <summary>The height of the point it looks at.</summary>
            public float TargetY;
        }

        /// <summary>The camera never leaves the room (the room is drawn from inside), so big tanks are framed from as far as fits.</summary>
        public const float MaxDistance = 46f;

        /// <summary>The shot for a tank of any shape: a deep (round) or tall one is framed from further back, looking a little higher.</summary>
        public static Shot ShotFor(float halfX, float halfZ, float glass)
        {
            float tall = Math.Max(0f, glass - TankLooks.GlassHeights[0]), deep = Math.Max(0f, halfZ - halfX * 0.6f);
            float d = Math.Max(25f, Math.Min(MaxDistance, halfX * 1.9f + 8f + deep * 0.5f + tall * 1.2f));
            return new Shot { Yaw = -40f, Pitch = 30f, Distance = d, ShiftX = -0.34f, ShiftY = -0.1f, TargetY = 2f + tall * 0.35f };
        }

        /// <summary>A slow sway while the title is up (degrees of yaw and pitch at <paramref name="seconds"/>).</summary>
        public static void Drift(float seconds, out float yaw, out float pitch)
        {
            yaw = 5f * (float)Math.Sin(seconds * 0.12f);
            pitch = 1.5f * (float)Math.Sin(seconds * 0.09f + 1f);
        }

        /// <summary>How long the fly-in into the tank takes, in seconds.</summary>
        public const float FlyInSeconds = 1.6f;

        /// <summary>Smooth start and finish: 0 at 0, 1 at 1.</summary>
        public static float EaseInOut(float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return t < 0.5f ? 4f * t * t * t : 1f - (float)Math.Pow(-2f * t + 2f, 3) / 2f;
        }

        /// <summary>The angle from <paramref name="a"/> to <paramref name="b"/> the short way round, a share <paramref name="t"/> of the way (degrees).</summary>
        public static float LerpAngle(float a, float b, float t)
        {
            float d = (b - a) % 360f;
            if (d > 180f) d -= 360f;
            if (d < -180f) d += 360f;
            return a + d * t;
        }

        // ---------------------------------------------------------------- the pictures

        /// <summary>
        /// The lily pad clock: a lily pad with its notch, a cream clock face with hands at ten past
        /// ten (a smile), and a little fly resting on the rim. <paramref name="size"/> pixels square.
        /// </summary>
        public static UiImage LilyPadClock(int size)
        {
            var c = new UiIcons.Canvas();
            // The pad: a circle with a wedge cut out towards the top right.
            const int steps = 72;
            var pts = new float[(steps + 2) * 2];
            int n = 0;
            pts[n++] = 0.5f; pts[n++] = 0.5f;
            for (int k = 0; k <= steps; k++)
            {
                double a = (-50.0 + 340.0 * k / steps) * Math.PI / 180.0; // from just past the notch round to it
                pts[n++] = 0.5f + 0.46f * (float)Math.Cos(a);
                pts[n++] = 0.53f + 0.44f * (float)Math.Sin(a);
            }
            c.Shape(Green).Poly(pts);
            // Veins from the middle.
            var vein = c.Shape(DeepGreen.WithAlpha(0.35f), false);
            for (int k = 0; k < 9; k++)
            {
                double a = (-30.0 + 320.0 * k / 8) * Math.PI / 180.0;
                vein.Line(0.5f, 0.53f, 0.5f + 0.4f * (float)Math.Cos(a), 0.53f + 0.38f * (float)Math.Sin(a), 0.006f);
            }
            // The face.
            c.Shape(Cream).Circle(0.5f, 0.53f, 0.3f);
            var ticks = c.Shape(UiIcons.Ink, false);
            for (int k = 0; k < 12; k++)
            {
                double a = k * Math.PI / 6;
                float r0 = k % 3 == 0 ? 0.21f : 0.24f;
                ticks.Line(0.5f + r0 * (float)Math.Cos(a), 0.53f + r0 * (float)Math.Sin(a), 0.5f + 0.27f * (float)Math.Cos(a), 0.53f + 0.27f * (float)Math.Sin(a), k % 3 == 0 ? 0.014f : 0.008f);
            }
            // Ten past ten: the hour hand towards the ten, the minute hand towards the two.
            var hands = c.Shape(UiIcons.Ink, false);
            hands.Line(0.5f, 0.53f, 0.5f + 0.15f * (float)Math.Cos(Rad(210)), 0.53f + 0.15f * (float)Math.Sin(Rad(210)), 0.02f);
            hands.Line(0.5f, 0.53f, 0.5f + 0.22f * (float)Math.Cos(Rad(-30)), 0.53f + 0.22f * (float)Math.Sin(Rad(-30)), 0.014f);
            c.Shape(Lime).Circle(0.5f, 0.53f, 0.03f);
            // A fly resting on the pad at the bottom left.
            c.Shape(Rgba.Hex(0xDDEEF2, 0.85f)).Circle(0.17f, 0.8f, 0.05f).Circle(0.25f, 0.78f, 0.05f);
            c.Shape(Rgba.Hex(0x2E2A2A)).Circle(0.21f, 0.84f, 0.035f);
            return c.Render(size, 0.022f);
        }

        /// <summary>
        /// The ribbon behind "TIME FOR": a green band with sharp, notched tails folded behind it,
        /// <paramref name="width"/> by <paramref name="height"/> pixels.
        /// </summary>
        public static UiImage Ribbon(int width, int height)
        {
            var c = new UiIcons.Canvas();
            float w = (float)width / height;
            // The tails, behind and a little lower, darker where they fold.
            c.Shape(DeepGreen).Poly(0.02f, 0.3f, 0.5f, 0.3f, 0.5f, 0.96f, 0.02f, 0.96f, 0.2f, 0.63f);
            c.Shape(DeepGreen).Poly(w - 0.02f, 0.3f, w - 0.5f, 0.3f, w - 0.5f, 0.96f, w - 0.02f, 0.96f, w - 0.2f, 0.63f);
            // The folds where the band turns back into the tails.
            c.Shape(Rgba.Hex(0x16290F)).Poly(0.32f, 0.78f, 0.5f, 0.78f, 0.5f, 0.96f);
            c.Shape(Rgba.Hex(0x16290F)).Poly(w - 0.32f, 0.78f, w - 0.5f, 0.78f, w - 0.5f, 0.96f);
            // The band, with a lighter stripe along its top edge.
            c.Shape(Green).Poly(0.32f, 0.06f, w - 0.32f, 0.06f, w - 0.32f, 0.78f, 0.32f, 0.78f);
            c.Shape(Lime.WithAlpha(0.55f), false).Poly(0.36f, 0.12f, w - 0.36f, 0.12f, w - 0.36f, 0.2f, 0.36f, 0.2f);
            return c.Render(width, height, 0.045f);
        }

        /// <summary>A soft round speck of dust for the light in the room, <paramref name="size"/> pixels, white.</summary>
        public static UiImage Speck(int size)
        {
            var img = new UiImage(size, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size - 0.5f, dy = (y + 0.5f) / size - 0.5f;
                    float r = (float)Math.Sqrt(dx * dx + dy * dy) * 2f;
                    float a = r >= 1f ? 0f : (1f - r) * (1f - r);
                    img.Set(x, y, new Rgba(1f, 1f, 1f, a));
                }
            return img;
        }

        /// <summary>
        /// A fade across the screen from the left edge: dark warm brown at the left, clear past the
        /// middle, so the menu reads over the room. <paramref name="width"/> pixels wide, 1 high.
        /// </summary>
        public static UiImage Scrim(int width)
        {
            var img = new UiImage(width, 1);
            for (int x = 0; x < width; x++)
            {
                float t = (x + 0.5f) / width;
                float a = 0.72f * (1f - EaseInOut(Math.Min(1f, t / 0.92f)));
                img.Set(x, 0, new Rgba(0.09f, 0.06f, 0.04f, a));
            }
            return img;
        }

        private static double Rad(double degrees) => degrees * Math.PI / 180.0;
    }
}
