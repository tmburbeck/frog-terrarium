using System;

namespace FrogTerrarium.Simulation
{
    /// <summary>
    /// Ageing (infrastructure part 7): built pieces weather slowly. Stone, brick and wood grow moss
    /// and lichen, and metal rusts, faster where the air is damp and next to water; a dry tank stays
    /// clean. It is only a look: nothing breaks and nothing needs fixing. The player can clean a piece,
    /// age it by hand, or keep its look so it never changes. No randomness: the same tank weathers the
    /// same way every time.
    /// </summary>
    public static class Ageing
    {
        /// <summary>Sim seconds to weather fully in very damp air (before the water bonus).</summary>
        public const float FullSeconds = 2f * 3600f;
        /// <summary>No weathering at or below this humidity (%).</summary>
        public const float DryHumidity = 45f;
        /// <summary>Full speed at or above this humidity (%).</summary>
        public const float WetHumidity = 85f;
        /// <summary>Pieces this close to water (metres) weather half as fast again.</summary>
        public const float WaterReach = 0.6f;
        public const float WaterBonus = 1.5f;
        /// <summary>How much the inspector's "Age" button adds.</summary>
        public const float AgeStep = 0.25f;

        /// <summary>True for the pieces that weather: built pieces of stone, brick, wood and metal (not plants, hedges or the plastic playground, band and games).</summary>
        public static bool Ages(PartKind kind)
        {
            if (!MadeShapes.IsMade(kind) || kind == PartKind.Hedge) return false;
            return kind < PartKind.Slide || kind > PartKind.SkeeBall;
        }

        /// <summary>True when a piece mostly rusts rather than grows moss (iron railings and the metal lights).</summary>
        public static bool Rusts(PartKind kind)
            => kind == PartKind.IronFence || kind == PartKind.LampPost || kind == PartKind.PathLight || kind == PartKind.StringLights;

        /// <summary>How fast a piece weathers here, in wear per sim second (0 in dry air or for pieces that do not age).</summary>
        public static float Rate(World world, PlacedPart p)
        {
            if (!Ages(p.Kind) || p.KeepLook) return 0f;
            float h = world.Environment.HumidityAt(p.X, p.Z);
            float damp = (h - DryHumidity) / (WetHumidity - DryHumidity);
            if (damp <= 0f) return 0f;
            if (damp > 1f) damp = 1f;
            if (NearWater(world.Terrain, p)) damp *= WaterBonus;
            return damp / FullSeconds;
        }

        /// <summary>True if there is water under the piece or within <see cref="WaterReach"/> of its middle.</summary>
        public static bool NearWater(TerrainGrid terrain, PlacedPart p)
        {
            if (terrain.IsWater(p.X, p.Z)) return true;
            float r = WaterReach + 0.5f * Math.Max(p.SizeX, p.SizeZ);
            for (int k = 0; k < 8; k++)
            {
                double a = Math.PI * 2 * k / 8;
                if (terrain.IsWater(p.X + r * (float)Math.Cos(a), p.Z + r * (float)Math.Sin(a))) return true;
            }
            return false;
        }

        /// <summary>Weathers every piece by dt sim seconds.</summary>
        public static void Step(World world, float dt)
        {
            foreach (var p in world.Parts.All)
            {
                if (p.Wear >= 1f) continue;
                float rate = Rate(world, p);
                if (rate <= 0f) continue;
                p.Wear = Math.Min(1f, p.Wear + rate * dt);
            }
        }

        /// <summary>Plain words for the inspector, such as "Mossy (40%)".</summary>
        public static string Describe(PlacedPart p)
        {
            int pct = (int)Math.Round(p.Wear * 100f);
            string look = p.Wear < 0.05f ? "As new" : p.Wear < 0.35f ? (Rusts(p.Kind) ? "Spotted with rust" : "Weathered")
                : p.Wear < 0.75f ? (Rusts(p.Kind) ? "Rusty" : "Mossy") : (Rusts(p.Kind) ? "Rusted through" : "Overgrown");
            return look + " (" + pct + "%)";
        }
    }

    /// <summary>Weathers the built pieces once a second (see <see cref="Ageing"/>).</summary>
    public sealed class AgeingSystem : ISimSystem
    {
        public string Name => "Ageing";
        public int TicksPerSecond => 1;

        public void Tick(World world, float dt) => Ageing.Step(world, dt);
    }
}
