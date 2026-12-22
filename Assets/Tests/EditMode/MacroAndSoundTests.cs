using System;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Phase 8 part 9: the macro lens numbers and the tank's living sounds (see MacroLens and TankSounds).</summary>
    public class MacroAndSoundTests
    {
        private static World Tank()
        {
            var w = new World(9);
            w.Environment.AmbientTemperature = 24f;
            w.Environment.AmbientHumidity = 55f;
            w.Environment.ResetToAmbient();
            w.Environment.RefreshFromTerrain(w.Terrain);
            return w;
        }

        private static PlacedPart Add(World w, PartKind kind, float x, float z, bool snap = false)
        {
            var i = Parts.Info(kind);
            var ghost = new PlacedPart { Kind = kind, Scale = 1f, R = i.R, G = i.G, B = i.B, X = x, Z = z };
            if (snap) w.Parts.Snap(ghost, w.Terrain, true);
            var placed = w.Parts.Place(ghost, w.Terrain, out string why);
            Assert.IsNotNull(placed, kind + ": " + why);
            return placed;
        }

        // ------------------------------------------------------------------ lens

        [Test]
        public void Normal_KeepsTheOldGentleBlur()
        {
            foreach (float d in new[] { 0.5f, 2f, 8f, 30f })
                Assert.AreEqual(Math.Max(1f, Math.Min(32f, 8.7f / d)), MacroLens.Aperture(LensMode.Normal, d), 1e-5f, "same lens as before at " + d);
            Assert.AreEqual(50f, MacroLens.FocalLength(LensMode.Normal));
        }

        [Test]
        public void Macro_AndTiltShift_BlurMore()
        {
            foreach (float d in new[] { 0.5f, 1f, 3f })
            {
                // Blur grows with focal length squared over the f-number.
                float Blur(LensMode m) => MacroLens.FocalLength(m) * MacroLens.FocalLength(m) / MacroLens.Aperture(m, d);
                Assert.Greater(Blur(LensMode.Macro), Blur(LensMode.Normal) * 2f, "macro at " + d);
                Assert.Greater(Blur(LensMode.TiltShift), Blur(LensMode.Macro), "tilt-shift at " + d);
            }
            Assert.That(MacroLens.Aperture(LensMode.TiltShift, 100f), Is.EqualTo(1f), "never wider than f/1");
        }

        [Test]
        public void CheapBlur_StartsBehindTheSubject_AndIsTighterForMacro()
        {
            foreach (LensMode m in Enum.GetValues(typeof(LensMode)))
            {
                MacroLens.Gaussian(m, 4f, out float start, out float end, out float radius);
                Assert.Greater(start, 4f, m + ": what you look at stays sharp");
                Assert.Greater(end, start, m.ToString());
                Assert.That(radius, Is.InRange(0.5f, 1.5f), m + ": Unity's Gaussian radius range");
            }
            MacroLens.Gaussian(LensMode.Normal, 4f, out float ns, out _, out _);
            MacroLens.Gaussian(LensMode.Macro, 4f, out float ms, out _, out _);
            MacroLens.Gaussian(LensMode.TiltShift, 4f, out float ts, out _, out _);
            Assert.Less(ms, ns);
            Assert.Less(ts, ms);
        }

        [Test]
        public void LensKey_CyclesThroughEveryMode()
        {
            var m = LensMode.Normal;
            m = MacroLens.Next(m); Assert.AreEqual(LensMode.Macro, m);
            m = MacroLens.Next(m); Assert.AreEqual(LensMode.TiltShift, m);
            m = MacroLens.Next(m); Assert.AreEqual(LensMode.Normal, m);
            Assert.AreEqual(0f, MacroLens.ExtraSaturation(LensMode.Normal));
            Assert.Greater(MacroLens.ExtraSaturation(LensMode.TiltShift), 0f, "tilt-shift looks like a bright toy");
        }

        // ------------------------------------------------------------------ chorus

        [Test]
        public void Chorus_IsHigherAndFasterWhenWarm()
        {
            Assert.AreEqual(1f, TankSounds.ChorusPitch(TankSounds.CallTemperature), 1e-6f);
            Assert.AreEqual(1f, TankSounds.ChorusTempo(TankSounds.CallTemperature), 1e-6f);
            Assert.Greater(TankSounds.ChorusPitch(28f), TankSounds.ChorusPitch(20f));
            Assert.Greater(TankSounds.ChorusTempo(28f), TankSounds.ChorusTempo(20f));
            // Tempo changes much more than pitch, as in real frogs.
            Assert.Greater(TankSounds.ChorusTempo(28f) - 1f, 3f * (TankSounds.ChorusPitch(28f) - 1f));
            Assert.That(TankSounds.ChorusPitch(60f), Is.EqualTo(1.12f).Within(1e-6f), "never squeaky");
            Assert.That(TankSounds.ChorusTempo(-20f), Is.EqualTo(0.5f).Within(1e-6f), "cold frogs slow down, the cold itself silences them");
        }

        // ------------------------------------------------------------------ rustle

        [Test]
        public void Leaves_RustleWhenPushedThrough()
        {
            var w = Tank();
            var fern = Add(w, PartKind.Fern, 1f, 1f);
            Assert.AreSame(fern, TankSounds.LeafyAt(w, 1f, 1f));
            Assert.IsNull(TankSounds.LeafyAt(w, -3f, -3f), "open ground is quiet");
            Add(w, PartKind.Rock, -3f, -3f);
            Assert.IsNull(TankSounds.LeafyAt(w, -3f, -3f), "rocks don't rustle");
            Assert.IsTrue(TankSounds.IsLeafy(PartKind.LeafLitter));

            Assert.AreEqual(0f, TankSounds.RustleVolume(0.05f, 0.1f), "sitting still makes no sound");
            Assert.Greater(TankSounds.RustleVolume(1.5f, 0.1f), TankSounds.RustleVolume(0.3f, 0.1f), "faster is louder");
            Assert.Greater(TankSounds.RustleVolume(0.5f, 0.3f), TankSounds.RustleVolume(0.5f, 0.02f), "bigger is louder");
            Assert.LessOrEqual(TankSounds.RustleVolume(10f, 5f), 1f);
        }

        // ------------------------------------------------------------------ drips

        [Test]
        public void DryTank_HasNoDrips()
        {
            var w = Tank();
            foreach (var d in w.Devices.All) d.Active = false;
            Assert.AreEqual(0, TankSounds.CountDrips(w));
            Assert.AreEqual(TankSounds.DripSource.None, TankSounds.FindDrip(w, 0.5f, 0.5f, out _, out _, out _));
        }

        [Test]
        public void Drips_ComeFromWaterfallsMistersFoggedGlassAndWetLeaves()
        {
            var w = Tank();
            foreach (var d in w.Devices.All) d.Active = false;
            Add(w, PartKind.WallWaterfall, 0f, 0f, snap: true);
            Assert.AreEqual(1, TankSounds.CountDrips(w));
            Assert.AreEqual(TankSounds.DripSource.Waterfall, TankSounds.FindDrip(w, 0f, 0.5f, out _, out _, out _));

            var mister = w.Devices.Add(DeviceKind.Mister, 3f, 1f);
            mister.Active = true;
            Assert.AreEqual(2, TankSounds.CountDrips(w));
            Assert.AreEqual(TankSounds.DripSource.Mister, TankSounds.FindDrip(w, 0.99f, 0.5f, out float mx, out _, out float mz));
            Assert.AreEqual(mister.Z, mz, 1e-4f);
            Assert.That(Math.Abs(mx - mister.X), Is.LessThanOrEqualTo(0.6f + 1e-4f), "under the spray");

            w.Environment.GlassFog[SurfaceWater.Front] = 0.9f;
            Assert.AreEqual(3, TankSounds.CountDrips(w));
            Assert.AreEqual(TankSounds.DripSource.Glass, TankSounds.FindDrip(w, 0.99f, 0.5f, out _, out _, out float gz));
            Assert.AreEqual(-w.HalfSizeZ, gz, 1e-4f, "on the front glass");

            var fern = Add(w, PartKind.Fern, 2f, -2f);
            Assert.AreEqual(3, TankSounds.CountDrips(w), "a dry fern doesn't drip");
            var env = w.Environment;
            for (int i = 0; i < env.Wet.Length; i++) env.Wet[i] = 0.8f;
            Assert.AreEqual(4, TankSounds.CountDrips(w), "a soaked one does");
            Assert.Less(TankSounds.DripGap(4), TankSounds.DripGap(1), "more drips, closer together");
            Assert.That(TankSounds.DripGap(1000), Is.GreaterThanOrEqualTo(0.35f), "never a constant rattle");
        }

        [Test]
        public void Room_IsQuieterAtNight()
        {
            Assert.Greater(TankSounds.RoomGap(1f, 0.5f), TankSounds.RoomGap(0f, 0.5f));
            Assert.That(TankSounds.RoomGap(0f, 0f), Is.GreaterThanOrEqualTo(40f), "an occasional sound, not a background track");
        }

        [Test]
        public void NewSounds_AreMadeAndDiffer()
        {
            foreach (var kind in new[] { SoundKind.Drip, SoundKind.Rustle, SoundKind.Room })
                CollectionAssert.AreNotEqual(SoundSynth.Make(kind, 1), SoundSynth.Make(kind, 2), kind + " takes differ");
            Assert.Less(SoundSynth.RoughPitch(SoundSynth.Make(SoundKind.Room)), 800f, "the room is muffled through the glass");
            Assert.Less(SoundSynth.Make(SoundKind.Drip).Length, SoundSynth.SampleRate / 4, "a drip is short");
        }
    }
}
