using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>What a portrait shows besides the skin: life stage, eyes open or shut, and the mutations you can see.</summary>
    public struct PortraitPose
    {
        public LifeStage Stage;
        public bool EyesShut;
        public ushort Mutations;
    }

    /// <summary>
    /// A frog's face for its card in the menus, drawn as a sticker like the menu icons (ink outline, flat
    /// colours) from the same <see cref="SkinLook"/> the 3D frog is painted with: its colours, spots,
    /// blotches, bars, lip stripe, warts, eye colour and pupil shape, plus teeth, claws, giant eyes and
    /// long or stubby legs when it has those mutations. Each frog's markings fall in their own places.
    /// Presentation only: no randomness from the simulation, the same frog always looks the same.
    /// </summary>
    public static class FrogPortrait
    {
        private static readonly Rgba Ink = UiIcons.Ink, White = Rgba.Hex(0xFFFFFF), Backdrop = Rgba.Hex(0xD9EBC0),
            Water = Rgba.Hex(0xA9D6EE), Pupil = Rgba.Hex(0x1A120A), Tooth = Rgba.Hex(0xFFFDF4), Egg = Rgba.Hex(0xE6F0D2);

        /// <summary>The ink edge is thinner than on the small icons, since the portrait is shown bigger.</summary>
        private const float InkShare = 0.022f;

        /// <summary>Draws the portrait <paramref name="size"/> pixels square (draw big, show smaller).</summary>
        public static UiImage Draw(in SkinLook look, PortraitPose pose, int size)
        {
            var c = new UiIcons.Canvas();
            if (pose.Stage == LifeStage.Egg) { Eggs(c, look); return c.Render(size, InkShare); }
            if (pose.Stage == LifeStage.Tadpole) { Tadpole(c, look); return c.Render(size, InkShare); }

            bool teeth = Mutations.Shows(pose.Mutations, Mutation.Teeth);
            bool claws = Mutations.Shows(pose.Mutations, Mutation.Claws);
            bool giantEyes = Mutations.Shows(pose.Mutations, Mutation.GiantEyes);
            bool longLegs = Mutations.Shows(pose.Mutations, Mutation.LongLegs);
            bool stubby = Mutations.Shows(pose.Mutations, Mutation.StubbyLegs);
            bool young = pose.Stage < LifeStage.Adult;

            var back = C(look.Back);
            var mark = C(Rgb.Lerp(look.Back, look.Mark, Clamp(look.Contrast, 0f, 1f)));
            var belly = C(look.Belly);
            var toe = C(Rgb.Lerp(look.Back, look.Toe, Math.Max(0.35f, look.ToeTint)));
            var r = new Hash(look.Seed);

            c.Shape(Backdrop, false).Circle(0.5f, 0.5f, 0.48f);

            // Back legs, folded at the sides (longer or shorter with the leg mutations).
            float legOut = longLegs ? 0.07f : stubby ? -0.05f : 0f;
            c.Shape(back).Circle(0.19f - legOut, 0.78f, 0.13f + legOut * 0.5f).Circle(0.81f + legOut, 0.78f, 0.13f + legOut * 0.5f);
            c.Shape(toe).Circle(0.13f - legOut, 0.9f, 0.06f).Circle(0.87f + legOut, 0.9f, 0.06f);

            // Head and body as one shape, with the eye bumps on top. Froglets have bigger heads and eyes.
            float eyeR = (giantEyes ? 0.155f : 0.12f) + (young ? 0.02f : 0f);
            float eyeY = 0.3f, eyeX = 0.28f;
            if (look.Horns > 0.1f)
            {
                // A pointed flap of skin over each eye.
                float tip = eyeY - eyeR - 0.06f - 0.08f * look.Horns;
                c.Shape(back).Poly(eyeX - 0.1f, eyeY - 0.06f, eyeX - 0.05f, tip, eyeX + 0.09f, eyeY - 0.08f)
                    .Poly(1f - eyeX - 0.09f, eyeY - 0.08f, 1f - eyeX + 0.05f, tip, 1f - eyeX + 0.1f, eyeY - 0.06f);
            }
            c.Shape(back)
                .Box(0.22f, 0.5f, 0.78f, 0.92f, 0.18f)
                .Box(0.13f, 0.3f, 0.87f, 0.68f, 0.19f)
                .Circle(eyeX, eyeY, eyeR + 0.035f).Circle(1f - eyeX, eyeY, eyeR + 0.035f);
            c.Shape(belly, false).Box(0.34f, 0.7f, 0.66f, 0.9f, 0.12f);

            // Markings, kept inside the head and back.
            int spots = (int)Math.Round(look.Spots * 7f);
            for (int k = 0; k < spots; k++)
            {
                float x = 0.24f + 0.52f * r.Next(), y = 0.44f + 0.18f * r.Next();
                if (Math.Abs(x - 0.5f) < 0.1f && y > 0.56f) continue; // keep the mouth clear
                c.Shape(mark, false).Circle(x, y, 0.022f + 0.014f * r.Next());
            }
            int blotches = (int)Math.Round(look.Blotches * 4f);
            for (int k = 0; k < blotches; k++)
            {
                float x = 0.26f + 0.48f * r.Next(), y = 0.38f + 0.12f * r.Next();
                c.Shape(mark, false).Circle(x, y, 0.045f + 0.025f * r.Next()).Circle(x + 0.03f, y + 0.02f, 0.035f);
            }
            if (look.Bars > 0.15f)
            {
                // Bars across the folded back legs.
                float t = 0.016f + 0.012f * look.Bars;
                for (int k = 0; k < 3; k++)
                {
                    float y = 0.71f + k * 0.055f;
                    c.Shape(mark, false).Line(0.1f - legOut, y, 0.27f - legOut * 0.5f, y + 0.03f, t).Line(0.9f + legOut, y, 0.73f + legOut * 0.5f, y + 0.03f, t);
                }
            }
            if (look.Warts > 0.2f)
            {
                var wart = C(look.Back.Times(0.78f));
                int n = (int)Math.Round(look.Warts * 10f);
                for (int k = 0; k < n; k++)
                    c.Shape(wart, false).Circle(0.2f + 0.6f * r.Next(), 0.42f + 0.2f * r.Next(), 0.012f + 0.008f * r.Next());
            }
            if (look.Lip > 0.2f)
            {
                // The pale stripe along the upper lip.
                var lip = C(Rgb.Lerp(look.Belly, new Rgb(1f, 1f, 1f), 0.4f));
                c.Shape(lip, false).Arc(0.5f, 0.36f, 0.27f, 0.018f + 0.01f * look.Lip, 35f, 145f);
            }

            // The mouth: a wide, contented smile.
            c.Shape(Ink, false).Arc(0.5f, 0.38f, 0.26f, 0.012f, 40f, 140f);
            if (teeth)
            {
                c.Shape(Tooth).Poly(0.4f, 0.625f, 0.445f, 0.63f, 0.42f, 0.69f).Poly(0.555f, 0.63f, 0.6f, 0.625f, 0.58f, 0.69f);
            }
            // Nostrils.
            c.Shape(Ink, false).Circle(0.46f, 0.46f, 0.009f).Circle(0.54f, 0.46f, 0.009f);

            // Eyes.
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? eyeX : 1f - eyeX;
                if (pose.EyesShut)
                {
                    // Lids down: the eye bump with a sleepy curve across it.
                    c.Shape(C(look.Back.Times(0.9f)), false).Circle(x, eyeY, eyeR);
                    c.Shape(Ink, false).Arc(x, eyeY - 0.02f, eyeR * 0.75f, 0.012f, 30f, 150f);
                    continue;
                }
                c.Shape(C(look.Iris)).Circle(x, eyeY, eyeR);
                float pw = eyeR * 0.75f, ph = eyeR * 0.32f;
                if (look.PupilShape > 0.5f) { float tmp = pw; pw = ph; ph = tmp; }
                c.Shape(Pupil, false).Box(x - pw, eyeY - ph, x + pw, eyeY + ph, Math.Min(pw, ph) * 0.95f);
                c.Shape(White, false).Circle(x - eyeR * 0.38f, eyeY - eyeR * 0.4f, eyeR * 0.2f);
            }

            // Front feet with toe pads (and claws).
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? 0.33f : 0.67f;
                c.Shape(toe).Circle(x, 0.9f, 0.055f).Circle(x - 0.05f, 0.93f, 0.025f).Circle(x + 0.05f, 0.93f, 0.025f);
                if (claws)
                    c.Shape(Ink, false).Line(x - 0.06f, 0.95f, x - 0.075f, 0.985f, 0.008f).Line(x, 0.955f, x, 0.99f, 0.008f)
                        .Line(x + 0.06f, 0.95f, x + 0.075f, 0.985f, 0.008f);
            }

            // A wet shine on the head, brighter for glossy frogs.
            if (look.Gloss > 0.1f)
                c.Shape(White.WithAlpha(0.25f + 0.45f * Math.Min(1f, look.Gloss)), false).Arc(0.5f, 0.6f, 0.2f, 0.014f, 245f, 295f);
            return c.Render(size, InkShare);
        }

        private static void Tadpole(UiIcons.Canvas c, in SkinLook look)
        {
            c.Shape(Water, false).Circle(0.5f, 0.5f, 0.48f);
            var body = C(look.Back);
            c.Shape(body).Poly(0.56f, 0.46f, 0.92f, 0.36f, 0.86f, 0.5f, 0.92f, 0.64f, 0.56f, 0.54f).Circle(0.4f, 0.5f, 0.2f);
            var r = new Hash(look.Seed);
            for (int k = 0; k < 5; k++)
                c.Shape(C(look.Mark), false).Circle(0.3f + 0.2f * r.Next(), 0.42f + 0.16f * r.Next(), 0.015f);
            c.Shape(C(look.Iris)).Circle(0.3f, 0.44f, 0.045f);
            c.Shape(Pupil, false).Circle(0.3f, 0.44f, 0.022f);
            c.Shape(White.WithAlpha(0.5f), false).Arc(0.4f, 0.5f, 0.15f, 0.012f, 200f, 250f);
        }

        private static void Eggs(UiIcons.Canvas c, in SkinLook look)
        {
            c.Shape(Water, false).Circle(0.5f, 0.5f, 0.48f);
            float[] xy = { 0.5f, 0.5f, 0.32f, 0.44f, 0.68f, 0.44f, 0.4f, 0.66f, 0.6f, 0.66f, 0.5f, 0.3f, 0.3f, 0.62f, 0.7f, 0.62f };
            var dot = C(look.Back.Times(0.6f));
            for (int k = 0; k < xy.Length; k += 2)
            {
                c.Shape(Egg).Circle(xy[k], xy[k + 1], 0.1f);
                c.Shape(dot, false).Circle(xy[k] + 0.01f, xy[k + 1] + 0.01f, 0.035f);
            }
        }

        private static Rgba C(Rgb c) => new Rgba(c.R, c.G, c.B, 1f);
        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

        /// <summary>A little number stream from the frog's seed, so its spots land in the same places every time.</summary>
        private struct Hash
        {
            private uint _h;
            public Hash(float seed) { _h = (uint)(seed * 1000f) * 747796405u + 2891336453u; }

            public float Next()
            {
                _h = _h * 747796405u + 2891336453u;
                uint w = ((_h >> (int)((_h >> 28) + 4u)) ^ _h) * 277803737u;
                w = (w >> 22) ^ w;
                return (w & 0xFFFFFF) / 16777216f;
            }
        }
    }
}
