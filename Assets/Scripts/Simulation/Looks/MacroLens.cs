using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>How the camera's focus blur looks (see <see cref="MacroLens"/>).</summary>
    public enum LensMode : byte
    {
        /// <summary>Everything in the tank is sharp, at any zoom. How the game is normally played.</summary>
        Normal = 0,
        /// <summary>A close-up macro lens: a much thinner slice is sharp, like a photo of a real frog.</summary>
        Macro = 1,
        /// <summary>Tilt-shift: only a thin band is sharp and colours are a touch brighter, so the tank looks like a tiny model.</summary>
        TiltShift = 2,
    }

    /// <summary>
    /// Phase 8 part 9: the numbers behind the macro lens, kept free of the engine so they can be
    /// tested. The game hands them to Unity's depth of field effect, only while the player has picked
    /// macro or tilt-shift: the normal lens blurs nothing. (It once blurred gently behind what the
    /// camera looks at, but that softened most of the tank as soon as you zoomed out a little.)
    ///
    /// There are two kinds of blur. "Bokeh" is the good-looking one (round, soft blur in front of and
    /// behind the subject) but costs a lot on slower graphics chips. "Gaussian" is a cheap blur of
    /// only what is behind the subject; the game uses it when High detail is off, which it is by
    /// default on Snapdragon (ARM) laptops.
    /// </summary>
    public static class MacroLens
    {
        public const int ModeCount = 3;

        public static string Name(LensMode mode) =>
            mode == LensMode.Macro ? "Macro" : mode == LensMode.TiltShift ? "Tilt-shift" : "Normal";

        /// <summary>The next mode, for the lens key (Normal, Macro, Tilt-shift, then round again).</summary>
        public static LensMode Next(LensMode mode) => (LensMode)(((int)mode + 1) % ModeCount);

        /// <summary>True for the lenses that blur what is not in focus; the normal lens keeps everything sharp.</summary>
        public static bool Blurs(LensMode mode) => mode != LensMode.Normal;

        /// <summary>The lens length in millimetres: longer lenses blur more at the same distance.</summary>
        public static float FocalLength(LensMode mode) =>
            mode == LensMode.TiltShift ? 135f : 85f;

        /// <summary>
        /// The f-number (smaller is blurrier). It opens up with distance so the blur is strong at any
        /// zoom, but never wider than f/1.
        /// </summary>
        public static float Aperture(LensMode mode, float focusDistance)
        {
            float d = Math.Max(0.1f, focusDistance);
            float k = mode == LensMode.TiltShift ? 2f : 3.5f;
            return Math.Max(1f, Math.Min(32f, k / d));
        }

        /// <summary>
        /// For the cheap blur: where it starts and where it is at full strength, as distances from
        /// the camera, and how strong it gets (Unity's Gaussian radius, 0.5 to 1.5). Things nearer
        /// than the start stay sharp. Unity's blend rises steeply: the picture is fully blurred
        /// about a sixth of the way from start to end, not at the end.
        /// </summary>
        public static void Gaussian(LensMode mode, float focusDistance, out float start, out float end, out float radius)
        {
            float d = Math.Max(0.1f, focusDistance);
            if (mode == LensMode.TiltShift) { start = d * 1.02f; end = d * 1.35f; radius = 1.5f; }
            else { start = d * 1.08f; end = d * 1.8f; radius = 1.2f; }
        }

        /// <summary>Extra colour (saturation) and contrast for the toy-model look of tilt-shift; 0 otherwise.</summary>
        public static float ExtraSaturation(LensMode mode) => mode == LensMode.TiltShift ? 14f : 0f;
        public static float ExtraContrast(LensMode mode) => mode == LensMode.TiltShift ? 6f : 0f;
    }
}
