using System;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>UI polish part 1: the menu styles and the pictures the menus are drawn with.</summary>
    public class UiLooksTests
    {
        [Test]
        public void EveryMenuStyle_HasANameAndSeeableWriting()
        {
            for (int t = 0; t < UiPalette.Count; t++)
            foreach (bool contrast in new[] { false, true })
            {
                var p = UiPalette.For((UiTheme)t, contrast);
                Assert.IsNotEmpty(p.Name);
                // Writing must stand out from the panel behind it (and more so in high contrast).
                float diff = Math.Abs(Luma(p.Text) - Luma(p.PanelTop));
                Assert.Greater(diff, contrast ? 0.7f : 0.45f, p.Name + (contrast ? " high contrast" : ""));
                Assert.Greater(Math.Abs(Luma(p.OnText) - Luma(p.OnTop)), 0.3f, p.Name + ": a switched-on button's writing");
            }
            Assert.AreEqual("Moss glass", UiPalette.NameOf(UiTheme.MossGlass));
        }

        [Test]
        public void APanelPicture_IsRoundedWithASoftShadow_AndStretchesInTheMiddle()
        {
            var p = UiPalette.For(UiTheme.MossGlass, false);
            var img = UiShapes.Box(UiShapes.PanelLook(p));
            int pad = img.OutLeft;
            Assert.Greater(pad, 0, "room for the shadow");
            // The very corner of the box is cut away by the rounding; the middle is the panel colour.
            var corner = img.Get(pad, pad);
            var middle = img.Get(img.Width / 2, img.Height / 2);
            Assert.Less(corner.A, middle.A);
            Assert.AreEqual(p.PanelTop.A, middle.A, 0.05f);
            // Shadow below the box, nothing far above it.
            Assert.Greater(img.Get(img.Width / 2, img.Height - 3).A, 0f);
            Assert.AreEqual(0f, img.Get(0, 0).A, 0.01f);
            // The fixed edges leave a stretchy middle.
            Assert.Less(img.Left + img.Right, img.Width);
            Assert.Less(img.Top + img.Bottom, img.Height);
        }

        [Test]
        public void TheCrossAndTick_AreDrawnInTheirMiddles()
        {
            var cross = UiShapes.Cross(22, new Rgba(1f, 1f, 1f), 2.2f);
            Assert.Greater(cross.Get(11, 11).A, 0.9f, "the strokes cross in the middle");
            Assert.AreEqual(0f, cross.Get(11, 2).A, 0.01f);
            var tick = UiShapes.Tick(18, new Rgba(0f, 0f, 0f));
            Assert.Greater(tick.Get(7, 12).A, 0.5f);
            Assert.AreEqual(0f, tick.Get(2, 2).A, 0.01f);
        }

        [Test]
        public void ColoursLayer_LikeGlass()
        {
            var under = new Rgba(1f, 0f, 0f, 1f);
            var half = Rgba.Over(new Rgba(0f, 0f, 1f, 0.5f), under);
            Assert.AreEqual(1f, half.A, 1e-5f);
            Assert.AreEqual(0.5f, half.R, 1e-5f);
            Assert.AreEqual(0.5f, half.B, 1e-5f);
            Assert.AreEqual(0f, Rgba.Over(new Rgba(0f, 0f, 0f, 0f), new Rgba(0f, 0f, 0f, 0f)).A);
            var c = Rgba.Hex(0x7FCF5A);
            Assert.AreEqual(0x7F / 255f, c.R, 1e-5f);
        }

        [Test]
        public void EveryButtonPicture_IsDrawn_WithInkedEdges_AndClearCorners()
        {
            for (int i = 0; i < UiIcons.Count; i++)
            {
                var icon = (UiIcon)i;
                var img = UiIcons.Draw(icon, 32);
                int solid = 0, inky = 0;
                for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    var c = img.Get(x, y);
                    if (c.A > 0.9f) solid++;
                    if (c.A > 0.9f && Math.Abs(c.R - UiIcons.Ink.R) < 0.05f && Math.Abs(c.G - UiIcons.Ink.G) < 0.05f) inky++;
                }
                Assert.Greater(solid, 32 * 32 / 10, icon + " has a picture");
                Assert.Greater(inky, 10, icon + " has an inked outline");
                Assert.Less(img.Get(0, 0).A + img.Get(31, 0).A, 1.5f, icon + " leaves its corners mostly clear");
            }
        }

        [Test]
        public void Redo_IsUndoTheOtherWayRound()
        {
            var undo = UiIcons.Draw(UiIcon.Undo, 24);
            var redo = UiIcons.Draw(UiIcon.Redo, 24);
            for (int y = 0; y < 24; y++)
            for (int x = 0; x < 24; x++)
                Assert.AreEqual(undo.Get(x, y).A, redo.Get(23 - x, y).A, 0.02f);
        }

        private static float Luma(Rgba c) => 0.2126f * c.R + 0.7152f * c.G + 0.0722f * c.B;
    }
}
