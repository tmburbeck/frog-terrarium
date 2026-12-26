using System.Collections.Generic;
using FrogTerrarium.Simulation;

namespace FrogTerrarium.HudTests
{
    /// <summary>Tanks of every sort, for looking at the menus with.</summary>
    public static class Tanks
    {
        public static World Money(ulong seed = 12345)
        {
            var w = World.CreateStarterTank(seed, 8, 80);
            w.Economy.StartMoneyMode();
            return w;
        }

        /// <summary>Money mode in a round tank with the tallest glass.</summary>
        public static World RoundAndTall()
        {
            var w = Money();
            w.Economy.Money += 5000;
            TankLooks.SetRound(w, true, out _);
            TankLooks.SetGlass(w, 2, out _);
            return w;
        }

        /// <summary>The sandbox, with one of every device and building part that fits.</summary>
        public static World Full(ulong seed = 5)
        {
            var w = World.CreateStarterTank(seed, 12, 40);
            int k = 0;
            foreach (DeviceKind d in System.Enum.GetValues(typeof(DeviceKind))) w.Devices.Add(d, -6f + 2f * k++, -4f);
            foreach (var info in Parts.All)
                for (int t = 0; t < 40; t++, k++)
                    if (w.Parts.Place(new PlacedPart { Kind = info.Kind, X = -8f + k * 1.7f % 16f, Z = -5f + k * 0.9f % 10f }, w.Terrain, out _) != null) break;
            return w;
        }

        /// <summary>An awakened tank with two founded factions of eight frogs, at the stage asked for.</summary>
        public static World Awake(byte stage, bool money = false, ulong seed = 41)
        {
            var w = World.CreateStarterTank(seed, 0, 20);
            if (money) w.Economy.StartMoneyMode();
            AwakeningState.Start(w);
            if (stage == 0) return w;
            w.Awakening.Leaps = 1;
            w.Awakening.Stage = stage;
            for (int k = 0; k < 16; k++)
            {
                int i = w.AddFrog(k * 0.3f - 2f, 1f, k < 8 ? (byte)0 : (byte)1, k % 2 == 0 ? Sex.Female : Sex.Male);
                var g = w.Agents.Genes[i];
                g.Boldness = 0.5f;
                g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Spark, 1);
                w.Agents.Genes[i] = g;
            }
            w.Factions.Step(w, 1f);
            w.Language.Step(w, 1f);
            if (stage >= 5) for (int k = 0; k < TechState.Inventions; k++) w.Tech.Invented |= (ushort)(1 << k);
            if (stage == 7) { w.Awakening.Stage = 6; w.Awakening.Queue(AwakeningCard.Epilogue); w.Awakening.Dismiss(); w.Beyond.Quiet = 1f; w.Awakening.Step(w, 1f); }
            return w;
        }

        public static IEnumerable<string> Names()
        {
            yield return "money"; yield return "round"; yield return "full"; yield return "story";
            for (int k = 0; k <= AwakeningState.LastStage; k++) { yield return "awake-" + k; yield return "awake-" + k + "-money"; }
            foreach (var s in Scenarios.All) yield return "scenario-" + s.Id;
        }

        public static World Make(string name)
        {
            var w = name.Split('-');
            switch (w[0])
            {
                case "money": return Money();
                case "round": return RoundAndTall();
                case "full": return Full();
                case "story": return Story.Start(7);
                case "awake": return Awake(byte.Parse(w[1]), w.Length > 2);
                default: return Scenarios.Start(Scenarios.Find(byte.Parse(w[1])));
            }
        }
    }
}
