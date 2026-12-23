using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Phase 8 part 8: the ground gives under the frogs. Once a second:
    ///
    /// * A frog sitting on soft ground (soil, moss or sand, not rock, and not riding a playground piece) slowly
    ///   presses a shallow hollow under itself; a hopping or walking frog leaves fainter prints.
    ///   Sand takes the deepest prints, moss the shallowest. Bigger frogs press deeper.
    /// * Frogs with the Claws mutation dig: one that stays put for a while (dozing, hiding or
    ///   sheltering from the heat) scrapes a proper burrow and settles down into it.
    /// * Where frogs keep walking the ground packs hard, so a well-used route turns into a firm path
    ///   that takes no prints. Packing wears off slowly once they stop using it.
    /// * Dents spring back by a millimetre every <see cref="FadeSeconds"/> once nobody sits in them.
    ///
    /// A dent is kept in whole millimetres per terrain point (<see cref="TerrainGrid.Dent"/>) and is
    /// taken straight off the height, so frogs and parts sit in it. Changes only bump the chunk's
    /// <see cref="TerrainGrid.LookVersion"/>, so the ground is redrawn a couple of chunks at a time
    /// rather than all at once. No randomness. Saved from version 62.
    /// </summary>
    public static class Substrate
    {
        /// <summary>A millimetre, in metres.</summary>
        public const float Mm = 0.001f;
        /// <summary>How deep (mm) a grown frog sitting still presses, and its prints while moving.</summary>
        public const int SitDent = 12, StepDent = 4;
        /// <summary>How deep (mm) a clawed frog's burrow gets.</summary>
        public const int BurrowDepth = 45;
        /// <summary>Seconds a clawed frog stays put before it starts to dig.</summary>
        public const float BurrowAfter = 15f;
        /// <summary>Seconds for a dent to spring back by one millimetre (and for packing to ease by one step).</summary>
        public const float FadeSeconds = 20f;
        /// <summary>Packing (0-255) a point gains each second a frog walks over it.</summary>
        public const int TrafficFirm = 3;
        /// <summary>A frog moving slower than this (m/s) counts as sitting still.</summary>
        public const float StillBelow = 0.05f;

        /// <summary>How readily each ground layer takes a dent (rock takes none).</summary>
        public static float Softness(GroundLayer layer)
        {
            switch (layer)
            {
                case GroundLayer.Sand: return 1.3f;
                case GroundLayer.Moss: return 0.7f;
                case GroundLayer.Rock: return 0f;
                default: return 1f;
            }
        }

        /// <summary>The grid point nearest x, z.</summary>
        public static int NearestPoint(TerrainGrid t, float x, float z)
        {
            int px = (int)Math.Round((x - t.MinX) / t.CellSize), pz = (int)Math.Round((z - t.MinZ) / t.CellSize);
            px = px < 0 ? 0 : (px > t.CellsX ? t.CellsX : px);
            pz = pz < 0 ? 0 : (pz > t.CellsZ ? t.CellsZ : pz);
            return t.Index(px, pz);
        }

        /// <summary>Sets a point's dent, raising or lowering the ground to match.</summary>
        public static void SetDent(TerrainGrid t, int i, int mm)
        {
            mm = mm < 0 ? 0 : (mm > 255 ? 255 : mm);
            int old = t.Dent[i];
            if (mm == old) return;
            float h = t.Height[i] + (old - mm) * Mm;
            if (h < TerrainGrid.MinHeight) { mm -= (int)Math.Ceiling((TerrainGrid.MinHeight - h) / Mm); h = t.Height[i] + (old - mm) * Mm; }
            if (mm < 0 || mm == old) return;
            t.Height[i] = h;
            t.Dent[i] = (byte)mm;
            t.MarkLook(i % t.PointsX, i / t.PointsX);
        }

        /// <summary>How deep (mm) this frog wants the ground under it: 0 if it is not on soft ground.</summary>
        public static int WantedDent(World world, AgentStore a, int i, bool still, out int point)
        {
            var t = world.Terrain;
            point = NearestPoint(t, a.PosX[i], a.PosZ[i]);
            if (t.IsWater(a.PosX[i], a.PosZ[i])) return 0;
            if (a.RidePart[i] != 0) return 0; // riding a slide or lift
            float soft = Softness(t.Layer[point]) * (1f - t.Firm[point] / 255f);
            if (soft <= 0f) return 0;
            var sp = SpeciesCatalog.FrogOf(a, i);
            float size = sp.SizeFraction(a.Growth[i]) * sp.AdultSize / 0.25f;
            if (still && Burrows(a, i)) return Math.Min(BurrowDepth, (int)Math.Round(BurrowDepth * Math.Min(1.3f, soft)));
            return (int)Math.Round((still ? SitDent : StepDent) * size * soft);
        }

        /// <summary>True for a clawed frog that has stayed put long enough (dozing, hiding or out of the heat) to dig in.</summary>
        public static bool Burrows(AgentStore a, int i)
        {
            if (!Mutations.Shows(a.Genes[i].Visible, Mutation.Claws)) return false;
            var g = a.Goal[i];
            return (g == Goal.Sleep || g == Goal.Hide || g == Goal.SeekComfort || g == Goal.Idle) && a.GoalTime[i] >= BurrowAfter;
        }

        /// <summary>One second of frogs pressing and packing the ground, and old dents springing back.</summary>
        public static void Step(World world, float dt, ref float fadeTimer, ref byte[] pressed)
        {
            var t = world.Terrain;
            var a = world.Agents;
            if (pressed == null || pressed.Length != t.Dent.Length) pressed = new byte[t.Dent.Length];
            for (int i = 0; i < a.Count; i++)
            {
                if (!a.IsLandFrog(i)) continue;
                float speed = (float)Math.Sqrt(a.VelX[i] * a.VelX[i] + a.VelZ[i] * a.VelZ[i]);
                bool still = speed < StillBelow;
                int want = WantedDent(world, a, i, still, out int p);
                pressed[p] = 1;
                if (want > t.Dent[p])
                {
                    // Pressing in is gradual: a millimetre a second (a digging frog is quicker).
                    int step = want - t.Dent[p] > 10 && Burrows(a, i) ? 3 : 1;
                    SetDent(t, p, Math.Min(want, t.Dent[p] + step));
                    a.PosY[i] = MovementSystem.SurfaceHeight(world, a.PosX[i], a.PosZ[i]); // it settles into it
                }
                if (!still && t.Layer[p] != GroundLayer.Rock && t.Firm[p] < 255)
                {
                    int before = t.Firm[p] / 32;
                    t.Firm[p] = (byte)Math.Min(255, t.Firm[p] + TrafficFirm);
                    if (t.Firm[p] / 32 != before) t.MarkLook(p % t.PointsX, p / t.PointsX);
                }
            }
            fadeTimer += dt;
            if (fadeTimer < FadeSeconds) return;
            fadeTimer -= FadeSeconds;
            for (int i = 0; i < t.Dent.Length; i++)
            {
                if (t.Dent[i] > 0 && pressed[i] == 0) SetDent(t, i, t.Dent[i] - 1);
                if (t.Firm[i] > 0 && pressed[i] == 0)
                {
                    int before = t.Firm[i] / 32;
                    t.Firm[i]--;
                    if (t.Firm[i] / 32 != before) t.MarkLook(i % t.PointsX, i / t.PointsX);
                }
                pressed[i] = 0;
            }
            // Whatever stands on ground that sprang back rises with it.
            for (int i = 0; i < a.Count; i++)
                if (a.RidePart[i] == 0 && a.Id[i] != world.Derby.RacingId) a.PosY[i] = MovementSystem.SurfaceHeight(world, a.PosX[i], a.PosZ[i]);
        }

        /// <summary>The deepest dent and how many points are dented (for tests and the inspector).</summary>
        public static int Deepest(TerrainGrid t, out int dented)
        {
            int deepest = 0; dented = 0;
            for (int i = 0; i < t.Dent.Length; i++)
            {
                if (t.Dent[i] == 0) continue;
                dented++;
                if (t.Dent[i] > deepest) deepest = t.Dent[i];
            }
            return deepest;
        }
    }

    /// <summary>Runs the ground giving under the frogs (see <see cref="Substrate"/>) once a second.</summary>
    public sealed class SubstrateSystem : ISimSystem
    {
        private float _fade;
        private byte[] _pressed;
        public string Name => "Substrate";
        public int TicksPerSecond => 1;
        public void Tick(World world, float dt) => Substrate.Step(world, dt, ref _fade, ref _pressed);
    }
}
