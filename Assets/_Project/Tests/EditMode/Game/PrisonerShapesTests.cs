using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class PrisonerShapesTests
    {
        const int LevelAtlas = 512;
        const int LevelAtlasHeight = 640;
        const int LevelPixelsPerUnit = 2;
        const int ShopAtlas = 2048;
        const int ShopAtlasHeight = 2560;
        const int ShopPixelsPerUnit = 8;
        const int Gap = 2;

        static readonly string[] SkinFields =
            { "nearHand", "farHand", "neckSide", "neckFront", "headSide", "headFront", "headBack", "hoodSide", "hoodFront", "hoodBack" };

        static readonly string[] OutfitFields =
        {
            "nearLeg", "farLeg", "nearArm", "farArm", "nearShoe", "farShoe", "nearShoeFront", "farShoeFront", "torsoSide", "torsoFront", "torsoBack",
        };

        static readonly Rgba EyeWhite = Rgba.Hex("#efe6da");

        static HashSet<string> Names(IEnumerable<PartArt> parts) => new HashSet<string>(parts.Select(p => p.Name));

        static PartArt Part(string name) => PrisonerShapes.All().Single(p => p.Name == name);

        static bool Has(HashSet<string> names, string id, string view) => names.Contains(id + "_" + view) || names.Contains(id + "_any");

        static bool SameColour(Rgba a, Rgba b) => a.R == b.R && a.G == b.G && a.B == b.B;

        [Test]
        public void EveryItem_HasItsParts()
        {
            HashSet<string> names = Names(PrisonerShapes.All().Concat(PrisonerShapes.Playing()));

            foreach (ItemDef item in Catalogue.Items)
            {
                if (item.Slot == ItemSlot.Skin)
                    foreach (string field in SkinFields) Assert.IsTrue(names.Contains(item.Id + "_" + field), item.Id + "_" + field);
                else if (item.Slot == ItemSlot.Outfit)
                    foreach (string field in OutfitFields) Assert.IsTrue(names.Contains(item.Id + "_" + field), item.Id + "_" + field);
                else if (!item.Free)
                {
                    Assert.IsTrue(Has(names, item.Id, "front"), item.Id + " front");
                    Assert.IsTrue(Has(names, item.Id, "side") || item.Slot == ItemSlot.Extra && Has(names, item.Id, "any"), item.Id + " side");
                }
            }
        }

        [Test]
        public void OnlySunglassesAndThePlaster_LackABackView()
        {
            HashSet<string> names = Names(PrisonerShapes.All().Concat(PrisonerShapes.Playing()));

            foreach (ItemDef item in Catalogue.Items.Where(i => !i.Free && i.Slot >= ItemSlot.Cap))
                Assert.AreEqual(item.Id != "extra_sunglasses" && item.Id != "extra_plaster", Has(names, item.Id, "back"), item.Id);
        }

        [Test]
        public void EveryPart_BelongsToACatalogueItem()
        {
            foreach (PartArt part in PrisonerShapes.All())
                Assert.IsTrue(Catalogue.Items.Any(i => part.Name.StartsWith(i.Id + "_")), part.Name);
        }

        [Test]
        public void Names_AreUniqueAcrossBothLists()
        {
            CollectionAssert.AllItemsAreUnique(PrisonerShapes.All().Concat(PrisonerShapes.Playing()).Concat(ShopShapes.All()).Select(p => p.Name));
            CollectionAssert.AllItemsAreUnique(FigureShapes.All().Select(p => p.Name));
        }

        [Test]
        public void TheShopIcons_AreThere()
        {
            CollectionAssert.IsSupersetOf(Names(ShopShapes.All()),
                new[] { "icon_none", "icon_bracelet", "icon_beads", "icon_earring", "icon_plaster", "icon_watch", "ui_play", "ui_play_dark", "ui_back", "ui_turn", "ui_disc", "stage_window" });
        }

        [Test]
        public void ThePlayIcons_AreTheSameShapeWithTheColoursSwapped()
        {
            PartArt light = ShopShapes.All().Single(p => p.Name == "ui_play");
            PartArt dark = ShopShapes.All().Single(p => p.Name == "ui_play_dark");

            Assert.AreEqual(Rgba.Hex("#8CCBF5"), light.Shapes[0].Color);
            Assert.AreEqual(Rgba.Hex("#10202e"), light.Shapes[1].Color);
            Assert.AreEqual(light.Shapes[1].Color, dark.Shapes[0].Color);
            Assert.AreEqual(light.Shapes[0].Color, dark.Shapes[1].Color);
            FigureRaster.Bounds(light.Shapes, out int x0, out int y0, out int x1, out int y1);
            Assert.That(x1 - x0, Is.InRange(21, 22));
            Assert.That(y1 - y0, Is.InRange(15, 16));
        }

        [Test]
        public void TheNewOutfits_WearTheirColours()
        {
            Assert.IsTrue(Part("outfit_cook_torsoFront").Shapes.Any(s => SameColour(s.Color, Rgba.Hex("#ECE9E1"))));
            Assert.IsTrue(Part("outfit_cook_torsoFront").Shapes.Any(s => SameColour(s.Color, Rgba.Hex("#D13B3B"))), "the neck cloth");
            Assert.IsTrue(Part("outfit_green_torsoFront").Shapes.Any(s => SameColour(s.Color, Rgba.Hex("#6BA763"))));
            Assert.IsTrue(Part("outfit_green_torsoFront").Shapes.Any(s => SameColour(s.Color, Rgba.Hex("#cfd6df"))), "the buckle");
        }

        [Test]
        public void EveryAdCap_HasThreeViews_AndThePaperHatKeepsItsPeakAndBrim()
        {
            HashSet<string> names = Names(PrisonerShapes.All());
            foreach (string cap in new[] { "cap_paper", "cap_headband", "cap_straw" })
                foreach (string view in new[] { "front", "side", "back" })
                    Assert.IsTrue(names.Contains(cap + "_" + view), cap + "_" + view);

            FigureRaster.Bounds(Part("cap_paper_front").Shapes, out int x0, out int y0, out int x1, out _);
            Assert.AreEqual(-27, y0, "the peak");
            Assert.AreEqual(13, x1, "the brim ends");
            Assert.AreEqual(-13, x0, "the brim ends");
        }

        [Test]
        public void TheStrawHat_IsRaisedMoreOnTheSide_SoTheEyesStayClear()
        {
            FigureRaster.Bounds(Part("cap_straw_front").Shapes, out int fx0, out int fy0, out int fx1, out int fy1);
            FigureRaster.Bounds(Part("cap_straw_side").Shapes, out _, out int sy0, out _, out int sy1);

            Assert.AreEqual(31, fx1 - fx0, 1, "the brim is 31 wide");
            Assert.Less(sy0, fy0);
            Assert.Less(sy1, fy1);
        }

        [Test]
        public void ThePlaster_IsOnlyDrawnFromTheFrontAndTheSide_AndTheWatchFromAnyView()
        {
            HashSet<string> names = Names(PrisonerShapes.All());
            CollectionAssert.IsSupersetOf(names, new[] { "extra_plaster_front", "extra_plaster_side", "extra_watch_any", "extra_scarf_front", "extra_scarf_side", "extra_scarf_back" });
            Assert.IsFalse(names.Contains("extra_plaster_back"));
            Assert.IsFalse(names.Contains("extra_plaster_any"));

            FigureRaster.Bounds(Part("extra_plaster_front").Shapes, out int fx0, out _, out int fx1, out _);
            FigureRaster.Bounds(Part("extra_plaster_side").Shapes, out int sx0, out _, out int sx1, out _);
            Assert.Greater((fx0 + fx1) / 2f, 0f, "front: on the right cheek");
            Assert.Less((sx0 + sx1) / 2f, 0f, "side: toward the back of the face");
        }

        [Test]
        public void OnlyTheDarkestTones_DrawEyeWhites()
        {
            foreach (string tone in new[] { "skin_tone_1", "skin_tone_2", "skin_tone_3", "skin_tone_4", "skin_tone_5" })
                foreach (string view in new[] { "headFront", "headSide", "hoodFront", "hoodSide" })
                {
                    bool whites = Part(tone + "_" + view).Shapes.Any(s => SameColour(s.Color, EyeWhite));
                    Assert.AreEqual(tone == "skin_tone_4" || tone == "skin_tone_5", whites, tone + "_" + view);
                }
        }

        [Test]
        public void ANinjaCoversTheSkin_AndNobodyElseDoes()
        {
            Assert.IsTrue(PrisonerShapes.CoversSkin("outfit_ninja"));
            foreach (ItemDef item in Catalogue.InSlot(ItemSlot.Outfit).Where(i => i.Id != "outfit_ninja"))
                Assert.IsFalse(PrisonerShapes.CoversSkin(item.Id), item.Id);
        }

        [Test]
        public void EveryPart_HasAShapeAndRendersSomething()
        {
            foreach (PartArt part in PrisonerShapes.All().Concat(ShopShapes.All()))
            {
                Assert.IsNotEmpty(part.Shapes, part.Name);
                FigureRaster.Bounds(part.Shapes, out int x0, out int y0, out int x1, out int y1);
                Assert.Greater(x1, x0, part.Name);
                Assert.Greater(y1, y0, part.Name);
                Assert.IsTrue(FigureRaster.Render(part.Shapes, x0, y0, x1, y1).Any(p => p.A > 0), part.Name);
            }
        }

        [Test]
        public void AMaskedShape_NeverPaintsOutsideItsMask()
        {
            Shape outline = new Shape(true, -5, -5, 5, 5, 0f, float.PositiveInfinity, Rgba.Hex("#ffffff"));
            Shape rect = new Shape(false, -8, -2, 8, 8, 0f, float.PositiveInfinity, Rgba.Hex("#ff0000")).Inside(outline);
            Shape polygon = Shape.Polygon(Rgba.Hex("#00ff00"), new[] { -9f, -9f, 9f, -9f, 9f, 9f }).Inside(outline);

            int inside = 0;
            for (float y = -10; y <= 10; y += 0.25f)
                for (float x = -10; x <= 10; x += 0.25f)
                    foreach (Shape shape in new[] { rect, polygon })
                    {
                        if (!shape.Contains(x, y)) continue;
                        inside++;
                        Assert.IsTrue(outline.Contains(x, y), "(" + x + ", " + y + ")");
                    }
            Assert.Greater(inside, 100, "the masks still let their own shape through");
            Assert.IsFalse(rect.Contains(7, 0), "inside the rectangle, outside the mask");
        }

        [Test]
        public void APolygon_FillsByTheEvenOddRule()
        {
            var star = new[] { 0f, -10f, 5.9f, 8.1f, -9.5f, -3.1f, 9.5f, -3.1f, -5.9f, 8.1f };
            Shape shape = Shape.Polygon(Rgba.Hex("#ffffff"), star);

            Assert.IsTrue(shape.Contains(0, -7), "a tip");
            Assert.IsFalse(shape.Contains(0, 0), "the middle is wound twice, so it is a hole");
            Assert.IsFalse(shape.Contains(0, -11), "above the bounds");
            Assert.IsFalse(shape.Contains(9, 7), "inside the bounds, outside the star");
        }

        [Test]
        public void ALevelFigure_PacksIntoTheLevelAtlas()
        {
            Assert.DoesNotThrow(() => FigureRaster.Pack(Sizes(FigureShapes.All(), LevelPixelsPerUnit), LevelAtlas, LevelAtlasHeight, Gap));
        }

        [Test]
        public void TheShopFigures_PackIntoTheShopAtlas()
        {
            IReadOnlyList<PartArt> parts = PrisonerShapes.All().Concat(ShopShapes.All()).ToList();

            Assert.DoesNotThrow(() => FigureRaster.Pack(Sizes(parts, ShopPixelsPerUnit), ShopAtlas, ShopAtlasHeight, Gap));
        }

        static (int Width, int Height)[] Sizes(IReadOnlyList<PartArt> parts, int pixelsPerUnit) => parts.Select(p =>
        {
            FigureRaster.Bounds(p.Shapes, out int x0, out int y0, out int x1, out int y1);
            return ((x1 - x0) * pixelsPerUnit, (y1 - y0) * pixelsPerUnit);
        }).ToArray();
    }
}
