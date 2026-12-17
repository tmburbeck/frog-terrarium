using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Phase 8 part 6: the maths behind planted feet, the springy tongue, squish and wet skin (see FrogBody).</summary>
    public class FrogBodyTests
    {
        [Test]
        public void GroundTilt_LeansAlongTheSlope()
        {
            FrogBody.GroundTilt(0f, 0f, 0f, 0f, 1f, out float pitch, out float roll);
            Assert.AreEqual(0f, pitch, 1e-5f);
            Assert.AreEqual(0f, roll, 1e-5f);
            // Downhill ahead: nose down.
            FrogBody.GroundTilt(0f, 0.2f, 0f, 0f, 1f, out pitch, out _);
            Assert.AreEqual(11.3f, pitch, 0.1f);
            // A cliff is capped.
            FrogBody.GroundTilt(0f, 5f, 2f, 0f, 1f, out pitch, out roll);
            Assert.AreEqual(FrogBody.MaxTilt, pitch, 1e-4f);
            Assert.AreEqual(-FrogBody.MaxTilt, roll, 1e-4f);
        }

        [Test]
        public void TwoBone_ReachesATargetInRange_WithTheBonesKeptTheirLength()
        {
            var start = new V3(0f, 0f, 0f);
            var target = new V3(0f, -0.15f, 0.05f);
            Assert.IsTrue(FrogBody.TwoBone(start, target, 0.12f, 0.1f, new V3(0f, 0f, -1f), out var joint, out var end));
            Assert.AreEqual(0f, (end - target).Length, 1e-4f);
            Assert.AreEqual(0.12f, (joint - start).Length, 1e-4f);
            Assert.AreEqual(0.1f, (end - joint).Length, 1e-4f);
            Assert.Less(joint.Z, 0.05f, "the elbow bends back, the way the hint says");
        }

        [Test]
        public void TwoBone_TooFar_StretchesStraightTowardsIt()
        {
            Assert.IsFalse(FrogBody.TwoBone(new V3(0f, 0f, 0f), new V3(0f, -1f, 0f), 0.12f, 0.1f, new V3(0f, 0f, -1f), out _, out var end));
            Assert.AreEqual(-0.22f, end.Y, 1e-3f);
        }

        [Test]
        public void Tongue_Overshoots_ThenReelsBackIn()
        {
            Assert.AreEqual(0f, FrogBody.TongueOut(0f));
            float most = 0f;
            for (float t = 0f; t < FrogBody.TongueSeconds; t += 0.002f) most = System.Math.Max(most, FrogBody.TongueOut(t));
            Assert.Greater(most, 1.02f, "it shoots a little past the target");
            Assert.Less(most, 1.25f);
            Assert.AreEqual(0f, FrogBody.TongueOut(FrogBody.TongueSeconds), 1e-6f);
            Assert.Less(FrogBody.TongueOut(FrogBody.TongueSeconds - 0.01f), 0.05f);
        }

        [Test]
        public void TonguePoints_RunFromMouthToTip_AndSag()
        {
            var pts = new V3[FrogBody.TonguePoints];
            FrogBody.Tongue(new V3(0f, 0f, 0f), new V3(0f, 0f, 2f), 1f, 0f, pts);
            Assert.AreEqual(0f, pts[0].Z, 1e-6f);
            Assert.AreEqual(2f, pts[pts.Length - 1].Z, 1e-5f);
            Assert.Less(pts[pts.Length / 2].Y, -0.1f, "the middle sags");
        }

        [Test]
        public void Squish_SpringsBackToRound()
        {
            float amount = 0f, speed = 6f, most = 0f;
            for (int k = 0; k < 60; k++)
            {
                FrogBody.SquishStep(ref amount, ref speed, 1f / 60f);
                most = System.Math.Max(most, amount);
            }
            Assert.Greater(most, 0.1f);
            Assert.AreEqual(0f, amount, 0.02f, "settled within a second");
        }

        [Test]
        public void AgainstGlass_OnlyWhenPushingIntoAWall()
        {
            Assert.IsTrue(FrogBody.AgainstGlass(2f, 1f, 1.95f, 0f, 0.3f, 0f, 0.1f, out float nx, out float nz, out float push));
            Assert.AreEqual(1f, nx);
            Assert.AreEqual(0f, nz);
            Assert.AreEqual(0.3f, push, 1e-6f);
            Assert.IsFalse(FrogBody.AgainstGlass(2f, 1f, 1.95f, 0f, -0.3f, 0f, 0.1f, out _, out _, out _), "moving away");
            Assert.IsFalse(FrogBody.AgainstGlass(2f, 1f, 0f, 0f, 0.3f, 0f, 0.1f, out _, out _, out _), "in the middle");
            Assert.IsTrue(FrogBody.AgainstGlass(2f, 1f, 0f, -0.97f, 0f, -0.2f, 0.1f, out _, out nz, out _));
            Assert.AreEqual(-1f, nz);
        }

        [Test]
        public void Skin_IsWetInWaterAndRain_AndDriesInDryAir()
        {
            Assert.AreEqual(1f, FrogBody.WetTarget(30f, 0f, 0f, 0f, true));
            Assert.Greater(FrogBody.WetTarget(50f, 1f, 0f, 0f, false), 0.95f);
            float humid = FrogBody.WetTarget(90f, 0f, 0f, 0f, false), dry = FrogBody.WetTarget(30f, 0f, 0f, 0f, false);
            Assert.Greater(humid, dry + 0.4f);
            Assert.Less(FrogBody.WetTarget(90f, 0f, 0f, 1f, false), humid * 0.5f, "a thirsty frog dries out");

            // Soaks in fast, dries slowly.
            Assert.AreEqual(1f, FrogBody.EaseWet(0f, 1f, 2f), 1e-5f);
            Assert.AreEqual(0.5f, FrogBody.EaseWet(1f, 0f, 30f), 1e-5f);

            var look = new SkinLook { Back = new Rgb(0.2f, 0.6f, 0.2f), Gloss = 0.7f };
            var wet = look; FrogBody.ApplyWet(ref wet, 1f);
            var parched = look; FrogBody.ApplyWet(ref parched, 0f);
            Assert.Greater(wet.Gloss, parched.Gloss * 2f);
            Assert.Less(wet.Back.G, parched.Back.G);
        }
    }
}
