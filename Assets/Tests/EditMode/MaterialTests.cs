using FrogTerrarium.Simulation;
using NUnit.Framework;

namespace FrogTerrarium.Tests
{
    /// <summary>Infrastructure part 1: walls, posts, slabs, decks and ramps in other materials and patterns.</summary>
    public class MaterialTests
    {
        private static readonly PartKind[] Takers = { PartKind.Wall, PartKind.Pillar, PartKind.Slab, PartKind.Platform, PartKind.Ramp, PartKind.PavedPath,
            PartKind.TallWall, PartKind.RetainingWall, PartKind.ArchedWall, PartKind.RuinedWall, PartKind.Steps,
            PartKind.Column, PartKind.Roof, PartKind.Bridge, PartKind.Well, PartKind.Archway, PartKind.Tower };

        private static World FlatWorld()
        {
            var w = new World(19, 5f, 4f);
            return w;
        }

        private static PlacedPart Put(World w, PartKind kind, float x, float z, PartMaterial m, PartPattern pattern = PartPattern.Running)
        {
            var info = Parts.Info(kind);
            var p = w.Parts.Place(new PlacedPart { Kind = kind, X = x, Z = z, R = info.R, G = info.G, B = info.B, Material = m, Pattern = pattern }, w.Terrain, out string why);
            Assert.IsNotNull(p, why);
            return p;
        }

        [Test]
        public void OnlyBuildPieces_TakeMaterials()
        {
            foreach (var info in Parts.All)
            {
                bool takes = System.Array.IndexOf(Takers, info.Kind) >= 0;
                Assert.AreEqual(takes, PartMaterials.Takes(info.Kind), info.Name);
            }
            var rock = new PlacedPart { Kind = PartKind.Rock, Material = PartMaterial.Brick, Pattern = PartPattern.Basket };
            PartMaterials.Clean(rock);
            Assert.AreEqual(PartMaterial.Classic, rock.Material, "a rock is always a rock");
            Assert.AreEqual(PartPattern.Running, rock.Pattern);
        }

        [Test]
        public void Patterns_OnlyStick_WhereThereAreBlocks()
        {
            var timber = new PlacedPart { Kind = PartKind.Wall, Material = PartMaterial.Timber, Pattern = PartPattern.Herringbone };
            PartMaterials.Clean(timber);
            Assert.AreEqual(PartPattern.Running, timber.Pattern, "boards have no block pattern");
            var classicWall = new PlacedPart { Kind = PartKind.Wall, Pattern = PartPattern.Stacked };
            PartMaterials.Clean(classicWall);
            Assert.AreEqual(PartPattern.Stacked, classicWall.Pattern, "the classic stone wall is blocks too");
            var classicDeck = new PlacedPart { Kind = PartKind.Platform, Pattern = PartPattern.Stacked };
            PartMaterials.Clean(classicDeck);
            Assert.AreEqual(PartPattern.Running, classicDeck.Pattern, "the classic deck is boards");
            Assert.IsTrue(PartMaterials.ShowsPattern(PartKind.Ramp, PartMaterial.Cobble));
        }

        [Test]
        public void BlockCodes_ReadBackAsTheyWereWritten()
        {
            for (int m = 0; m < PartMaterials.All.Length; m++)
                for (int k = 0; k < PartMaterials.PatternCount; k++)
                {
                    float code = PartMaterials.BlockCode((PartMaterial)m, (PartPattern)k);
                    PartMaterials.FromBlockCode(code, out int pattern, out int size);
                    Assert.AreEqual(k, pattern);
                    Assert.That(size, Is.InRange(0, 3));
                }
            PartMaterials.FromBlockCode(PartMaterials.BlockCode(PartMaterial.Slate, PartPattern.Basket), out int p3, out int s3);
            Assert.AreEqual(3, p3);
            Assert.AreEqual(3, s3);
            Assert.AreEqual(0f, PartMaterials.BlockCode(PartMaterial.Classic, PartPattern.Running), "the classic wall keeps its old look");
        }

        [Test]
        public void DearerMaterials_CostMore_OnlyOnBuildPieces()
        {
            Assert.AreEqual(Economy.PartCost(PartKind.Wall, 1f), Economy.PartCost(PartKind.Wall, 1f, PartMaterial.Classic));
            Assert.Greater(Economy.PartCost(PartKind.Wall, 1f, PartMaterial.Slate), Economy.PartCost(PartKind.Wall, 1f, PartMaterial.Brick));
            Assert.Greater(Economy.PartCost(PartKind.Wall, 1f, PartMaterial.Brick), Economy.PartCost(PartKind.Wall, 1f));
            Assert.AreEqual(Economy.PartCost(PartKind.Rock, 1f), Economy.PartCost(PartKind.Rock, 1f, PartMaterial.Slate));
            var p = new PlacedPart { Kind = PartKind.Platform, Scale = 1f, Material = PartMaterial.Slate };
            Assert.AreEqual(Economy.PartCost(PartKind.Platform, 1f, PartMaterial.Slate), Economy.PartCost(p));
        }

        [Test]
        public void NaturalColour_FollowsTheMaterial()
        {
            PartMaterials.NaturalColour(PartKind.Wall, PartMaterial.Brick, out byte r, out byte g, out byte b);
            Assert.Greater(r, g, "brick is reddish");
            PartMaterials.NaturalColour(PartKind.Wall, PartMaterial.Classic, out r, out g, out b);
            var wall = Parts.Info(PartKind.Wall);
            Assert.AreEqual((wall.R, wall.G, wall.B), (r, g, b));
        }

        [Test]
        public void MaterialsAndPatterns_SurviveSaveAndLoad()
        {
            var w = FlatWorld();
            var wall = Put(w, PartKind.Wall, -2f, 0f, PartMaterial.Brick, PartPattern.Herringbone);
            var post = Put(w, PartKind.Pillar, 0f, 0f, PartMaterial.Slate, PartPattern.Stacked);
            var rock = Put(w, PartKind.Rock, 2f, 0f, PartMaterial.Classic);
            var back = SaveSystem.FromBytes(SaveSystem.ToBytes(w));
            Assert.AreEqual(PartMaterial.Brick, back.Parts.Find(wall.Id).Material);
            Assert.AreEqual(PartPattern.Herringbone, back.Parts.Find(wall.Id).Pattern);
            Assert.AreEqual(PartMaterial.Slate, back.Parts.Find(post.Id).Material);
            Assert.AreEqual(PartPattern.Stacked, back.Parts.Find(post.Id).Pattern);
            Assert.AreEqual(PartMaterial.Classic, back.Parts.Find(rock.Id).Material);
        }

        [Test]
        public void SaveWithAnUnknownMaterial_IsRefused()
        {
            var w = FlatWorld();
            Put(w, PartKind.Wall, 0f, 0f, PartMaterial.Cobble);
            byte[] data = SaveSystem.ToBytes(w);
            // The only part's material and pattern come just before the last thirty-one bytes
            // (version 20's "not a story" flag, version 21's Chaos mode flag, version 27's
            // weathering and kept-look flag for the part, version 28's table and tables bought,
            // version 29's back wall, height, hidden flag, room and back walls bought, and version
            // 30's deep relief flags, version 31's table finish and add-ons, version 34's living wall flags, and version 35's eight bytes of back wall sections).
            data[data.Length - 32 - BackdropTests.SculptBytes(w)] = 99; // and version 36's wall shaping
            var e = Assert.Throws<SaveFormatException>(() => SaveSystem.FromBytes(data));
            StringAssert.Contains("material", e.Message);
        }

        [Test]
        public void Blueprints_CarryMaterials_AndStayFormat1WhenClassic()
        {
            var w = FlatWorld();
            Put(w, PartKind.Wall, 0f, 0f, PartMaterial.Classic);
            Put(w, PartKind.Pillar, 1f, 0f, PartMaterial.Classic);
            string classic = Blueprint.FromParts(w.Parts, "Plain").ToText();
            byte[] data = System.Convert.FromBase64String(classic.Substring(Blueprint.TextPrefix.Length));
            Assert.AreEqual(1, System.BitConverter.ToInt32(data, 0), "older games can still open a classic blueprint");

            w.Parts.Find(1).Material = PartMaterial.Brick;
            w.Parts.Find(1).Pattern = PartPattern.Basket;
            string fancy = Blueprint.FromParts(w.Parts, "Fancy").ToText();
            data = System.Convert.FromBase64String(fancy.Substring(Blueprint.TextPrefix.Length));
            Assert.AreEqual(2, System.BitConverter.ToInt32(data, 0));
            var bp = Blueprint.FromText(fancy);
            var wall = bp.Parts.Find(p => p.Kind == PartKind.Wall);
            Assert.AreEqual(PartMaterial.Brick, wall.Material);
            Assert.AreEqual(PartPattern.Basket, wall.Pattern);

            var w2 = FlatWorld();
            Assert.AreEqual(2, bp.PlaceInto(w2.Parts, w2.Terrain, 0f, 0f, 0f, out string why), why);
            bool kept = false;
            foreach (var p in w2.Parts.All) if (p.Material == PartMaterial.Brick && p.Pattern == PartPattern.Basket) kept = true;
            Assert.IsTrue(kept, "placing a blueprint keeps the material");
        }

        [Test]
        public void SharedMaps_CarryMaterials()
        {
            var w = FlatWorld();
            Put(w, PartKind.Platform, 0f, 0f, PartMaterial.Cobble, PartPattern.Herringbone);
            string text = MapFile.FromWorld(w, "Yard").ToText();
            var map = MapFile.FromText(text);
            Assert.AreEqual(PartMaterial.Cobble, map.Parts[0].Material);
            Assert.AreEqual(PartPattern.Herringbone, map.Parts[0].Pattern);
            var game = map.CreateWorld(0, 0);
            Assert.AreEqual(PartMaterial.Cobble, game.Parts.All[0].Material);
            Assert.AreEqual(PartPattern.Herringbone, game.Parts.All[0].Pattern);
        }

        [Test]
        public void EveryPieceInEveryMaterial_HasASoundShape_InItsSizeBox()
        {
            foreach (var kind in Takers)
                foreach (var m in PartMaterials.All)
                    for (int k = 0; k < PartMaterials.PatternCount; k++)
                    {
                        string name = kind + " " + m.Name + " " + k;
                        var mesh = MadeShapes.Piece(kind, m.Material, (PartPattern)k);
                        bool usual = m.Material == PartMaterial.Classic && kind != PartKind.Wall && kind != PartKind.PavedPath && !MadeShapes.IsWallKind(kind) && kind != PartKind.Steps && !MadeShapes.IsStructureKind(kind)
                            || m.Material == PartMaterial.Timber && (kind == PartKind.Pillar || kind == PartKind.Platform || kind == PartKind.Ramp);
                        if (usual) { Assert.IsNull(mesh, name + " is drawn with its usual shape"); continue; }
                        Assert.IsNotNull(mesh, name);
                        Assert.Greater(mesh.TriangleCount, 4, name);
                        Assert.AreEqual(mesh.Positions.Length * 4, mesh.Extras.Length, name);
                        var info = Parts.Info(kind);
                        mesh.Bounds(out var min, out var max);
                        float slackX = 0.04f + info.SizeX * 0.08f, slackZ = 0.04f + info.SizeZ * 0.08f;
                        Assert.That(min.X, Is.GreaterThanOrEqualTo(-info.SizeX * 0.5f - slackX), name);
                        Assert.That(max.X, Is.LessThanOrEqualTo(info.SizeX * 0.5f + slackX), name);
                        Assert.That(min.Z, Is.GreaterThanOrEqualTo(-info.SizeZ * 0.5f - slackZ), name);
                        Assert.That(max.Z, Is.LessThanOrEqualTo(info.SizeZ * 0.5f + slackZ), name);
                        Assert.That(min.Y, Is.GreaterThanOrEqualTo(info.Path ? -MadeShapes.PathSkirt - 0.001f : -0.035f), name);
                        Assert.That(max.Y, Is.InRange(info.SizeY * 0.8f, info.SizeY * 1.25f + 0.05f), name);
                        // Block materials tell the shader their layout through the Blocks surface's w.
                        if (m.Blocks)
                        {
                            bool found = false;
                            float want = PartMaterials.BlockCode(m.Material, (PartPattern)k);
                            for (int e = 0; e < mesh.Extras.Length; e += 4)
                                if ((int)mesh.Extras[e] == (int)Surface.Blocks && System.Math.Abs(mesh.Extras[e + 3] - want) < 1e-4f) found = true;
                            Assert.IsTrue(found, name + " carries its block layout");
                        }
                    }
        }
    }
}
