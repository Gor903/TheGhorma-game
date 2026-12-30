using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class PrisonShapesTests
    {
        const int IconHalf = 24;
        // The library's green book leans out past the box, as in the concept.
        const int IconSlack = IconHalf + 1;

        static string[] Names() => PrisonShapes.All().Select(p => p.Name).ToArray();

        [Test]
        public void EveryNeighbour_HasHisOwnHeadHandsAndProp()
        {
            Assert.AreEqual(PrisonMap.Rooms - 1, PrisonShapes.Neighbours.Length);
            foreach (string name in PrisonShapes.Neighbours)
                CollectionAssert.IsSubsetOf(new[] { "head", "neck", "nearHand", "farHand", "prop" }.Select(p => "inmate_" + name + "_" + p), Names());
        }

        static Shape[] ShapesOf(string name)
        {
            PartArt part = PrisonShapes.All().SingleOrDefault(p => p.Name == name);
            Assert.IsNotNull(part, "no drawing of " + name);
            return part.Shapes;
        }

        static string HexOf(Shape s) => $"#{s.Color.R:x2}{s.Color.G:x2}{s.Color.B:x2}";

        [Test]
        public void EveryNeighbour_HasABareHead()
        {
            foreach (string name in PrisonShapes.Neighbours)
            {
                Shape[] bare = ShapesOf("inmate_" + name + "_bare");
                FigureRaster.Bounds(ShapesOf("inmate_" + name + "_head"), out int x0, out int y0, out int x1, out int y1);
                FigureRaster.Bounds(bare, out int bareX0, out int bareY0, out int bareX1, out int bareY1);
                Assert.AreEqual((x0, y0, x1, y1), (bareX0, bareY0, bareX1, bareY1), name);
                CollectionAssert.DoesNotContain(bare.Select(HexOf), "#222222", name + " has no eyes there");
            }
        }

        [TestCase("nico", "#7d4c2e", "#17100b")]
        [TestCase("tom", "#dcae8c", "#b9bcc4")]
        [TestCase("slick", "#c58d62", "#a8682a")]
        [TestCase("doc", "#e0b08a", "#5b4a3a")]
        [TestCase("sam", "#54321f", "#0d0907")]
        [TestCase("red", "#e6b897", "#c4501f")]
        [TestCase("rookie", "#a56b43", "#1e130c")]
        [TestCase("chef", "#c58d62", "#1b1512")]
        [TestCase("ed", "#d9a27c", "#c9a24a")]
        public void FromBehind_HisHairCoversHisHead(string name, string skin, string hair)
        {
            Shape[] back = ShapesOf("inmate_" + name + "_back");
            Assert.AreEqual(hair, HexOf(back.Last(s => s.Contains(0f, -7f))), "where his face would be");
            Assert.AreEqual(skin, HexOf(back.Last(s => s.Contains(0f, 0f))), "a little of his nape");
            // Eyes, the frame of glasses, a moustache and the mouth over a beard.
            string[] face = { "#222222", "#1b2230", "#7a4a1c", PrisonShapes.MouthOf(name) };
            CollectionAssert.IsEmpty(back.Select(HexOf).Intersect(face), "nothing of his face");
        }

        [Test]
        public void FromBehind_TheHatsStayOn_AndNoTwoLookTheSame()
        {
            CollectionAssert.IsSubsetOf(PrisonerShapes.All().Single(p => p.Name == "cap_beanie_back").Shapes.Select(HexOf), ShapesOf("inmate_rookie_back").Select(HexOf));
            CollectionAssert.IsSubsetOf(new[] { "#f1efe8", "#d5d9e0" }, ShapesOf("inmate_chef_back").Select(HexOf));
            CollectionAssert.AllItemsAreUnique(PrisonShapes.Neighbours.Select(name => string.Join(" ", ShapesOf("inmate_" + name + "_back").Select(HexOf))));
        }

        // Nobody's plain face may change because a face for the moods was cut out of it.
        [TestCase("nico", "#704328 #704328 #7d4c2e #17100b #3d2214 #222222 #222222")]
        [TestCase("tom", "#c99573 #c99573 #dcae8c #b9bcc4 #8a5a42 #222222 #222222 #b9bcc4 #8a5a42")]
        [TestCase("slick", "#b57f56 #b57f56 #c58d62 #a8682a #7a4a2f #222222 #222222 #7a4a1c")]
        [TestCase("doc", "#d3a37c #d3a37c #e0b08a #5b4a3a #8a5a42 #222222 #222222 #1b2230 #1b2230 #1b2230 #1b2230 #1b2230 #1b2230 #1b2230 #1b2230 #1b2230")]
        [TestCase("sam", "#4a2b1a #4a2b1a #54321f #0d0907 #2a170c #222222 #222222 #0d0907 #5a3524")]
        [TestCase("red", "#d9aa88 #d9aa88 #e6b897 #c4501f #8a5a42 #222222 #222222 #c4501f")]
        [TestCase("rookie", "#965f3a #965f3a #a56b43 #1e130c #6b3f25 #222222 #222222 #3e8e8a #2f7470 #e9e7e0 #57aca7 #2f7470 #2f7470 #2f7470 #2f7470 #2f7470")]
        [TestCase("chef", "#b57f56 #b57f56 #c58d62 #1b1512 #7a4a2f #222222 #222222 #f1efe8 #d5d9e0")]
        [TestCase("ed", "#c99573 #c99573 #d9a27c #c9a24a #8a5a42 #222222 #222222")]
        public void TheHead_IsUnchanged(string name, string colours) =>
            Assert.AreEqual(colours, string.Join(" ", ShapesOf("inmate_" + name + "_head").Select(HexOf)));

        [Test]
        public void TheFrightenedFaces_AreOnThisAtlasOnly()
        {
            foreach (ItemDef tone in Catalogue.InSlot(ItemSlot.Skin))
                CollectionAssert.IsSubsetOf(new[] { "scared_" + tone.Id + "_head", "scared_" + tone.Id + "_hood" }, Names());
            Assert.IsFalse(FigureShapes.All().Concat(PrisonerShapes.All()).Any(p => p.Name.StartsWith("scared_")), "the level's and the shop's atlases have no room");
        }

        [Test]
        public void EveryJobAndEveryKindOfClothes_HasADrawing()
        {
            foreach (JobDef job in JobCatalogue.All) CollectionAssert.Contains(Names(), "job_" + job.Id);
            CollectionAssert.IsSubsetOf(new[] { "clothes_prisoners", "clothes_sheets", "clothes_guards" }, Names());
            CollectionAssert.AllItemsAreUnique(Names());
        }

        [Test]
        public void EveryJobIcon_FitsTheConceptsBox()
        {
            foreach (PartArt part in PrisonShapes.All().Where(p => p.Name.StartsWith("job_")))
            {
                FigureRaster.Bounds(part.Shapes, out int x0, out int y0, out int x1, out int y1);
                Assert.IsTrue(x0 >= -IconSlack && y0 >= -IconHalf && x1 <= IconSlack && y1 <= IconHalf, part.Name);
            }
        }

        [Test]
        public void EveryThing_HasADrawing_ThatFitsTheConceptsBox()
        {
            CollectionAssert.IsSubsetOf(new[] { "sign_letter", "sign_bubble", "sign_bill", "sign_pointer" }, Names());
            foreach (ThingDef thing in ThingCatalogue.All)
            {
                PartArt part = PrisonShapes.All().Single(p => p.Name == "thing_" + thing.Id);
                FigureRaster.Bounds(part.Shapes, out int x0, out int y0, out int x1, out int y1);
                Assert.IsTrue(x0 >= -IconHalf && y0 >= -IconHalf && x1 <= IconHalf && y1 <= IconHalf, thing.Id);
            }
        }

        [Test]
        public void ThePrisonAtlas_HasRoom()
        {
            var sizes = PrisonShapes.All().Select(p =>
            {
                FigureRaster.Bounds(p.Shapes, out int x0, out int y0, out int x1, out int y1);
                return ((x1 - x0) * PrisonShapes.PixelsPerUnit, (y1 - y0) * PrisonShapes.PixelsPerUnit);
            }).ToList();
            Assert.DoesNotThrow(() => FigureRaster.Pack(sizes, PrisonShapes.AtlasWidth, PrisonShapes.AtlasHeight, 2));
        }

        // In the concept's jobs list the yellow book stands and the green one leans to the right.
        [Test]
        public void TheLibraryIcon_HasTheYellowBookUpright_AndTheGreenOneLeaning()
        {
            Shape[] books = PrisonShapes.All().First(p => p.Name == "job_library").Shapes;
            Shape yellow = books.Single(s => s.Color.R == 0xFF && s.Color.G == 0xD9 && s.Color.B == 0x8A);
            Shape green = books.Single(s => s.Color.R == 0x97 && s.Color.G == 0xC4 && s.Color.B == 0x59);
            Assert.AreEqual(9f, yellow.X1 - yellow.X0, 0.01f);
            Assert.Greater(green.X1 - green.X0, 8f + 1f);
            Assert.IsTrue(green.Contains(20.8f, -14f), "its top is right of where an upright book would end");
            Assert.IsFalse(green.Contains(13f, -14f), "so its top is not where an upright book's would be");
        }
    }
}
