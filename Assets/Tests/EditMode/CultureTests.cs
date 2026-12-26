using System.Collections.Generic;
using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Alternative reality, stage 2: frog-made art and clothes, styles, the patron's choices and fashion shows.</summary>
    public class CultureTests
    {
        /// <summary>A tank in the culture stage where every frog has the Spark.</summary>
        private static World Tank(ulong seed = 33, int frogs = 12)
        {
            var w = World.CreateStarterTank(seed, frogs, 0);
            AwakeningState.Start(w);
            w.Awakening.Dismiss();
            var a = w.Agents;
            for (int i = 0; i < a.Count; i++)
            {
                if (a.Kind[i] != AgentKind.Frog) continue;
                var g = a.Genes[i];
                g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Spark, 2);
                a.Genes[i] = g;
            }
            w.Awakening.Leaps = 1;
            w.Awakening.Stage = 2;
            return w;
        }

        /// <summary>Plays the whole simulation, with the frogs kept fed and the tank clean.</summary>
        private static void Play(World w, float seconds)
        {
            var sim = SimulationFactory.CreateDefault(w);
            var a = w.Agents;
            for (int s = 0; s < seconds; s++)
            {
                if (s % 30 == 0)
                {
                    w.Dirt = 0f;
                    for (int i = 0; i < a.Count; i++) { a.Hunger[i] = 0f; a.Thirst[i] = 0f; a.Fatigue[i] = 0f; a.Stress[i] = 0f; }
                }
                for (int k = 0; k < 4; k++) sim.Advance(0.25);
            }
        }

        private static int[] GrownFrogs(World w, int n)
        {
            var ids = new List<int>();
            for (int i = 0; i < w.Agents.Count && ids.Count < n; i++) if (CultureState.CanWear(w, w.Agents.Id[i])) ids.Add(w.Agents.Id[i]);
            Assume.That(ids.Count, Is.EqualTo(n));
            return ids.ToArray();
        }

        private static void Dress(World w, int id, Wearable wear, float hue)
        {
            var o = new Outfit { Wear = wear, Hue = hue };
            CultureState.WearColour(wear, hue, 0.5f, out o.R, out o.G, out o.B);
            w.Culture.Dressed[id] = o;
        }

        [Test]
        public void BeforeTheStage_NothingHappens()
        {
            var w = Tank();
            w.Awakening.On = false;
            Play(w, 300);
            Assert.IsTrue(w.Culture.Blank);
            Assert.AreEqual(0, w.Parts.Count);
            Assert.IsFalse(w.Culture.OrderArt(w, ArtForm.LeafFan, 0, 0, 0f, 0f, out string why));
            Assert.IsNotEmpty(why);
        }

        [Test]
        public void SparkedFrogs_MakeThingsByThemselves()
        {
            var w = Tank();
            Play(w, 15 * 60);
            var c = w.Culture;
            Assert.Greater(c.Works.Count + c.Dressed.Count, 2, "a few things in a quarter of an hour");
            Assert.AreEqual(w.Parts.Count, c.Works.Count, "every piece is an ordinary part");
            foreach (var work in c.Works)
            {
                var p = w.Parts.Find(work.PartId);
                Assert.IsTrue(CultureState.IsFrogMade(p.Kind));
                Assert.IsFalse(w.Terrain.IsWater(p.X, p.Z));
            }
            Assert.AreNotEqual(0, c.Firsts);
        }

        [Test]
        public void PlainFrogs_NeverMakeAnything()
        {
            var w = Tank();
            var a = w.Agents;
            for (int i = 0; i < a.Count; i++)
            {
                var g = a.Genes[i];
                g.Alleles = Mutations.WithCopies(g.Alleles, Mutation.Spark, 0);
                a.Genes[i] = g;
            }
            Play(w, 300);
            Assert.AreEqual(0, w.Parts.Count);
        }

        [Test]
        public void LoosePieces_AreTidiedAway_AndKeptOnesStay()
        {
            var w = Tank();
            var c = w.Culture;
            // Many quick pieces: the gap between them is skipped.
            int kept = 0;
            for (int k = 0; k < 40 && c.Styles[w.Agents.Species[0]].Made < 25; k++)
            {
                c.NextMake = 0f;
                Play(w, 45);
                if (kept == 0 && c.Works.Count > 0) { kept = c.Works[0].PartId; c.Keep(w, kept); }
            }
            int loose = 0;
            foreach (var work in c.Works) if (!work.Kept) loose++;
            Assert.LessOrEqual(loose, CultureState.MaxLoose);
            Assert.AreNotEqual(0, kept);
            Assert.IsNotNull(w.Parts.Find(kept), "a kept piece is never taken apart");
        }

        [Test]
        public void Encouraging_ChangesTheStyle()
        {
            var w = Tank();
            var c = w.Culture;
            byte species = w.Agents.Species[0];
            var s = c.StyleOf(w, species, w.Random.Get("culture"));
            var want = s.Favourite == ArtForm.LeafFan ? ArtForm.ShellRing : ArtForm.LeafFan;
            for (byte k = 0; k < c.Styles.Length; k++) c.Styles[k].WantForm = (byte)((int)want + 1);
            for (int k = 0; k < 40 && s.Made < 12; k++) { c.NextMake = 0f; Play(w, 45); }
            Assume.That(s.Made, Is.GreaterThanOrEqualTo(12));
            Assert.AreEqual(want, s.Favourite);
        }

        [Test]
        public void KeepingAndSendingBack_NudgeTheTaste()
        {
            var w = Tank();
            var c = w.Culture;
            var s = c.StyleOf(w, 0, w.Random.Get("culture"));
            PlacedPart Piece(ArtForm f, float x)
            {
                var p = w.Parts.Place(new PlacedPart { Kind = CultureState.KindOf(f), X = x, Z = 0f }, w.Terrain, out string why);
                Assert.IsNotNull(p, why);
                c.Works.Add(new ArtWork { PartId = p.Id, Maker = 1, Species = 0, Hue = 0.5f });
                return p;
            }
            for (int k = 0; k < CultureState.Forms; k++) s.Taste[k] = 0.4f;
            var a = Piece(ArtForm.PebbleStack, 0f);
            var b = Piece(ArtForm.ShellRing, 1f);
            c.Keep(w, a.Id);
            Assert.Greater(s.Taste[0], 0.5f);
            c.SendBack(w, b.Id);
            Assert.Less(s.Taste[2], 0.3f);
            Assert.IsNull(w.Parts.Find(b.Id));
            Assert.AreEqual(1, c.Works.Count);
        }

        [Test]
        public void TwoTanks_HaveDifferentStyles()
        {
            var seen = new HashSet<string>();
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var w = World.CreateStarterTank(seed * 17, 2, 0);
                var s = w.Culture.StyleOf(w, 0, w.Random.Get("culture"));
                seen.Add(s.Favourite + " " + s.FavouriteDress + " " + CultureState.ColourName(s.Hue));
            }
            Assert.GreaterOrEqual(seen.Count, 9, "of 12 tanks");
        }

        [Test]
        public void AnOrder_IsMadeWhereItWasAsked_AndKept()
        {
            var w = Tank();
            w.Economy.Enabled = true;
            w.Economy.Money = 100;
            var c = w.Culture;
            Assert.IsTrue(c.OrderArt(w, ArtForm.PebbleSpiral, 1, 4, 1f, 1f, out string why), why);
            Assert.AreEqual(100 - CultureState.SizeCost[1], w.Economy.Money, 0.01);
            Assert.IsFalse(c.OrderArt(w, ArtForm.PebbleSpiral, 1, 0, 1f, 1f, out _), "one at a time");
            for (int k = 0; k < 10 && c.Order != null; k++) Play(w, 60);
            Assert.IsNull(c.Order);
            var work = c.Works.Find(x => x.Kept);
            var p = w.Parts.Find(work.PartId);
            Assert.AreEqual(PartKind.PebbleSpiral, p.Kind);
            Assert.AreEqual(CultureState.SizeScale[1], p.Scale, 1e-4f);
            Assert.AreEqual("Pool blue", CultureState.ColourName(work.Hue));
            Assert.Less((p.X - 1f) * (p.X - 1f) + (p.Z - 1f) * (p.Z - 1f), 4.1f);
        }

        [Test]
        public void CancellingAnOrder_GivesAllTheMoneyBack()
        {
            var w = Tank();
            w.Economy.Enabled = true;
            w.Economy.Money = 100;
            Assert.IsTrue(w.Culture.OrderOutfit(w, GrownFrogs(w, 1)[0], Wearable.LeafHat, 0, out _));
            w.Culture.CancelOrder(w);
            Assert.AreEqual(100, w.Economy.Money, 0.01);
            Assert.IsNull(w.Culture.Order);
        }

        [Test]
        public void AnOutfitOrder_DressesThatFrog()
        {
            var w = Tank();
            var c = w.Culture;
            int frog = GrownFrogs(w, 3)[2];
            Assert.IsTrue(c.OrderOutfit(w, frog, Wearable.ShellPendant, 6, out string why), why);
            for (int k = 0; k < 10 && c.Order != null; k++) Play(w, 60);
            Assert.AreEqual(Wearable.ShellPendant, c.Dressed[frog].Wear);
            Assert.AreEqual("Blossom pink", CultureState.ColourName(c.Dressed[frog].Hue));
        }

        [Test]
        public void ThemesAreJudgedOnTheOutfits()
        {
            var w = Tank();
            var ids = new List<int>(GrownFrogs(w, 4));
            foreach (int id in ids) Dress(w, id, Wearable.LeafHat, 0.98f);
            Dress(w, ids[0], Wearable.LeafHat, 0.02f); // close to 0.98 round the wheel
            Assert.AreEqual(60, w.Culture.Judge(w, ShowTheme.MatchingSet, ids).Theme);
            Assert.AreEqual(60, w.Culture.Judge(w, ShowTheme.OneColour, ids).Theme);
            Assert.AreEqual(0, w.Culture.Judge(w, ShowTheme.OneOfEach, ids).Theme);
            Assert.Less(w.Culture.Judge(w, ShowTheme.Rainbow, ids).Theme, 10);
            for (int k = 0; k < 4; k++) Dress(w, ids[k], (Wearable)(k + 1), 0.25f * k);
            Assert.AreEqual(60, w.Culture.Judge(w, ShowTheme.OneOfEach, ids).Theme);
            Assert.AreEqual(60, w.Culture.Judge(w, ShowTheme.Rainbow, ids).Theme);
            Assert.AreEqual(0, w.Culture.Judge(w, ShowTheme.OneColour, ids).Theme);
        }

        [Test]
        public void AFashionShow_WalksScoresAndPays()
        {
            var w = Tank();
            w.Economy.Enabled = true;
            var c = w.Culture;
            var ids = new List<int>(GrownFrogs(w, 4));
            Assert.IsFalse(c.StartShow(w, ShowTheme.MatchingSet, ids, 0f, 0f, out _), "nobody is dressed");
            foreach (int id in ids) Dress(w, id, Wearable.MossScarf, 0.3f);
            Assert.IsTrue(c.StartShow(w, ShowTheme.MatchingSet, ids, 0f, 0f, out string why), why);
            Play(w, CultureState.ShowSeconds + 5);
            Assert.IsFalse(c.ShowOn);
            Assert.AreEqual(1, c.Shows);
            Assert.Greater(c.LastShow.Value.Walk, 5, "the models went to their places");
            Assert.GreaterOrEqual(c.ShowStars, 1);
            Assert.AreEqual(c.Points, w.Goals.BonusPoints);
            Assert.AreEqual(-1, System.Array.IndexOf(c.Offers, (byte)ShowTheme.MatchingSet), "new themes next time");
            Assert.IsFalse(c.StartShow(w, (ShowTheme)c.Offers[0], ids, 0f, 0f, out _), "a rest in between");
        }

        [Test]
        public void FrogMadePieces_DontCountAsThePlayersBuilding()
        {
            var w = Tank();
            var p = w.Parts.Place(new PlacedPart { Kind = PartKind.ShellRing, X = 0f, Z = 0f }, w.Terrain, out _);
            w.Culture.Works.Add(new ArtWork { PartId = p.Id, Species = 0 });
            var brief = new Commission { SincePart = 0 };
            Assert.AreEqual(0, CommissionBoard.Examine(w, brief).Pieces);
            w.Culture.Keep(w, p.Id);
            Assert.AreEqual(1, CommissionBoard.Examine(w, brief).Pieces, "a kept piece can be part of an exhibit");
        }

        [Test]
        public void CultureSavesAndLoads_AndPlaysOnTheSame()
        {
            var w = Tank();
            Play(w, 600);
            w.Culture.OrderArt(w, ArtForm.InsectDish, 2, 3, 0f, 0f, out _);
            byte[] bytes = SaveSystem.ToBytes(w);
            var copy = SaveSystem.FromBytes(bytes);
            CollectionAssert.AreEqual(bytes, SaveSystem.ToBytes(copy));
            // Culture alone plays on exactly the same (animals are free to differ a little after a load).
            for (int k = 0; k < 600; k++) { w.Culture.Step(w, 1f); copy.Culture.Step(copy, 1f); }
            CollectionAssert.AreEqual(SaveSystem.ToBytes(w), SaveSystem.ToBytes(copy));
        }

        [Test]
        public void EveryShape_FitsItsPart_AndEveryOutfitIsSmall()
        {
            for (int f = 0; f < CultureState.Forms; f++)
                for (int v = 0; v < NatureShapes.Variants; v++)
                {
                    var kind = CultureState.KindOf((ArtForm)f);
                    var info = Parts.Info(kind);
                    Assert.AreEqual(kind, info.Kind);
                    foreach (var p in NatureShapes.Build(kind, v).Positions)
                    {
                        Assert.LessOrEqual(System.Math.Abs(p.X), 0.5f * info.SizeX + 0.02f, info.Name);
                        Assert.LessOrEqual(System.Math.Abs(p.Z), 0.5f * info.SizeZ + 0.02f, info.Name);
                        Assert.That(p.Y, Is.InRange(-0.02f, info.SizeY + 0.02f), info.Name);
                    }
                }
            for (int k = 1; k <= CultureState.Wearables; k++) Assert.That(FrogOutfits.Of((Wearable)k, 0).Length, Is.InRange(1, 14));
        }
    }
}
