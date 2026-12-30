using System.Collections.Generic;
using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class HomeLayoutTests
    {
        const float Eps = 0.05f;

        [Test]
        public void OnTheConceptsScreen_ItIsTheConcept()
        {
            var layout = new HomeLayout(1080f, 2400f);
            Assert.AreEqual(192f, layout.Block.Y, Eps);
            Assert.AreEqual(1902f, layout.Block.Bottom, Eps);
            Assert.AreEqual(40f, layout.Button(0).X, Eps);
            Assert.AreEqual(2112f, layout.Button(0).Y, Eps);
            Assert.AreEqual(1040f, layout.Button(3).Right, Eps);
            Assert.AreEqual(900f, layout.Popup.H, Eps);
            Assert.AreEqual(70f, layout.Popup.X, Eps);
            Assert.AreEqual(640f, layout.Popup.Y, Eps);
            Assert.AreEqual(940f, layout.Popup.W, Eps);
            Assert.AreEqual(230f, layout.Title.W, Eps);
            Assert.AreEqual(new Box(296f, 68f, 56f, 56f).X, layout.BadgeStar.X, Eps);
            Assert.AreEqual(366f, layout.BadgeName.X, Eps);
            Assert.AreEqual(102f, layout.BadgePay.Y, Eps);
            Assert.AreEqual(154f, layout.Marks(2, 133f).W, Eps);
            Assert.AreEqual(566f + 14.5f, layout.Marks(2, 133f).Y, Eps);
            Assert.AreEqual(40f + 133f + 34f + 18f, layout.Marks(2, 133f).X, Eps, "right of the tag in a left cell");
            Assert.AreEqual(1040f - (133f + 34f) - 18f, layout.Marks(3, 133f).Right, Eps, "left of the tag in a right cell");
        }

        [Test]
        public void ThePopup_KeepsItsPlaceFromTheMiddle_OnOtherScreens()
        {
            Assert.AreEqual(640f + 120f, new HomeLayout(1080f, 2640f).Popup.Y, Eps);
            Assert.AreEqual(640f * 0.8f, new HomeLayout(1080f, 1920f).Popup.Y, Eps);
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2640f)]
        [TestCase(720f, 1600f)]
        [TestCase(1600f, 2560f)]
        [TestCase(966f, 2147f)]
        public void NothingOverlaps_OrLeavesTheScreen(float width, float height)
        {
            var layout = new HomeLayout(width, height);
            var boxes = new List<Box> { layout.Header, layout.Block, layout.Hint, layout.CoverFace };
            for (int i = 0; i < HomeLayout.Buttons; i++) boxes.Add(layout.Button(i));
            var screen = new Box(0f, 0f, width, height);
            for (int i = 0; i < boxes.Count; i++)
            {
                Assert.IsTrue(screen.Contains(boxes[i]), "box " + i);
                for (int j = 0; j < i; j++) Assert.IsFalse(boxes[i].Overlaps(boxes[j]), i + " over " + j);
            }
            Assert.IsTrue(screen.Contains(layout.Popup));
            Assert.IsTrue(screen.Contains(layout.Note));
            Assert.GreaterOrEqual(layout.Note.Y + layout.NoteOk.Y, layout.Popup.Y + layout.PopupOk.Bottom - Eps, "a double tap on the seen OK must not close the note");
            Assert.LessOrEqual(layout.Title.Right, layout.Balance.X + Eps);

            Assert.IsTrue(screen.Contains(layout.CoverTap), "the cover button's tap area is on screen");
            Assert.IsTrue(layout.CoverTap.Contains(layout.CoverFace));
            Assert.IsFalse(layout.CoverTap.Overlaps(layout.Block));
            for (int i = 0; i < HomeLayout.Buttons; i++) Assert.IsFalse(layout.CoverTap.Overlaps(layout.Button(i)), "cover over button " + i);
            Assert.LessOrEqual(height - layout.CoverHeight, layout.CoverTap.Y + Eps, "the stick starts above it");
            Assert.Greater(layout.CoverTap.H, 0f);
            Assert.IsTrue(screen.Contains(layout.ShortNote));
            Assert.GreaterOrEqual(layout.ShortNote.Y + layout.ShortNoteOk.Y, layout.Popup.Y + layout.PopupOk.Bottom - Eps, "a double tap on the seen OK must not close the short note");

            Assert.IsTrue(layout.Header.Contains(layout.BadgeStar) && layout.Header.Contains(layout.BadgeName) && layout.Header.Contains(layout.BadgePay), "the badge is in the header");
            Assert.LessOrEqual(layout.Title.Right, layout.BadgeStar.X + Eps, "clear of the title");
            Assert.LessOrEqual(layout.BadgeName.Right, layout.Balance.X + Eps, "clear of the balance");
            Assert.LessOrEqual(layout.BadgePay.Right, layout.Balance.X + Eps);
            Assert.IsFalse(layout.BadgeName.Overlaps(layout.BadgePay));
            Assert.IsFalse(layout.BadgeStar.Overlaps(layout.BadgeName));

            for (int room = 1; room < PrisonMap.Rooms; room++)
            {
                const float tagText = 120f;
                Box tag = layout.Tag(room, tagText);
                Box row = layout.Marks(room, tagText);
                float pad = TrustMarks.FramePad * layout.Unit;
                var framed = new Box(row.X - pad, row.Y - pad, row.W + 2f * pad, row.H + 2f * pad);
                var cell = new Box(layout.Block.X + PrisonPlan.CellX(room) * layout.Unit, layout.Block.Y + (PrisonPlan.CellY(room) - PrisonPlan.BlockY) * layout.Unit,
                    PrisonPlan.CellWidth * layout.Unit, PrisonPlan.CellHeight * layout.Unit);
                Assert.IsTrue(cell.Contains(framed), "marks inside cell " + room);
                Assert.IsFalse(framed.Overlaps(tag), "marks clear of the tag " + room);
                float bubbleTop = layout.Block.Y + (PrisonPlan.LetterY(room) - 60f - PrisonPlan.BlockY) * layout.Unit;
                Assert.Less(framed.Bottom, bubbleTop, "marks above the letter bubble " + room);
                Assert.IsFalse(framed.Overlaps(new Box(layout.Block.X + (PrisonPlan.BarsX(room) - PrisonPlan.BarsWidth / 2f) * layout.Unit, cell.Y, PrisonPlan.BarsWidth * layout.Unit, cell.H)), "marks clear of the bars " + room);
                // A name's text is as wide as its font, which shrinks with the screen.
                Box giftTag = layout.Tag(room, tagText * layout.Unit);
                Box giftRow = layout.Marks(room, tagText * layout.Unit);
                var giftFrame = new Box(giftRow.X - pad, giftRow.Y - pad, giftRow.W + 2f * pad, giftRow.H + 2f * pad);
                Box gift = layout.Gift(room, tagText * layout.Unit);
                Assert.IsTrue(cell.Contains(gift), "gift sign inside cell " + room);
                Assert.IsFalse(gift.Overlaps(giftTag), "gift sign clear of his name " + room);
                Assert.IsFalse(gift.Overlaps(giftFrame), "gift sign clear of the marks " + room);
                Assert.IsFalse(gift.Overlaps(new Box(layout.Block.X + (PrisonPlan.BarsX(room) - PrisonPlan.BarsWidth / 2f) * layout.Unit, cell.Y, PrisonPlan.BarsWidth * layout.Unit, cell.H)), "gift sign clear of the bars " + room);
                Assert.AreEqual(giftRow.Y + giftRow.H / 2f, gift.Y + gift.H / 2f, Eps, "on the marks' middle line " + room);
                Box speech = layout.Speech(room, 280f * layout.Unit);
                Assert.IsTrue(cell.Contains(speech), "speech inside cell " + room);
                Assert.IsFalse(speech.Overlaps(tag), "speech clear of his name " + room);
                Assert.IsFalse(speech.Overlaps(framed), "speech clear of the marks " + room);
                Assert.LessOrEqual(speech.Bottom, cell.Y + 104f * layout.Unit, "speech above his head " + room);
                Assert.That(layout.SpeechTailX(room), Is.InRange(speech.X + 12f * layout.Unit, speech.Right - 12f * layout.Unit), "the tail hangs from the speech " + room);
                float feet = layout.Block.X + PrisonPlan.BarsStandX(room) * layout.Unit;
                Assert.AreEqual(PrisonPlan.OnTheLeft(room) ? 10f : -10f, (layout.SpeechTailX(room) - feet) / layout.Unit, Eps, "over the head that leans to the bars " + room);
                for (float u = 0f; u <= 1f; u += 0.05f)
                {
                    Box pop = layout.Pop(room, u);
                    Assert.IsTrue(screen.Contains(pop), "pop on screen " + room);
                    Assert.GreaterOrEqual(pop.Y, layout.Header.Bottom - Eps, "pop under the header " + room);
                    Assert.IsTrue(cell.Contains(pop), "pop inside cell " + room + " at " + u);
                    Assert.IsFalse(pop.Overlaps(framed), "pop clear of the marks " + room + " at " + u);
                    Assert.IsFalse(pop.Overlaps(tag), "pop clear of his name " + room + " at " + u);
                }
                Assert.AreEqual(layout.Block.X + PrisonPlan.FeetX(room) * layout.Unit, layout.Pop(room, 0.3f).X + layout.Pop(room, 0.3f).W / 2f, Eps, "centred on his feet");
                Assert.Less(layout.Pop(room, 1f).Y, layout.Pop(room, 0f).Y, "it rises");
            }
            Assert.AreEqual(0f, layout.Marks(0, 100f).W, "none in his own cell");
            Box ownTag = layout.Tag(0, 150f * layout.Unit);
            Box shield = layout.Shield;
            var ownCell = new Box(layout.Block.X + PrisonPlan.CellX(0) * layout.Unit, layout.Block.Y + (PrisonPlan.CellY(0) - PrisonPlan.BlockY) * layout.Unit,
                PrisonPlan.CellWidth * layout.Unit, PrisonPlan.CellHeight * layout.Unit);
            Assert.IsTrue(ownCell.Contains(shield), "the shield is inside his cell");
            Assert.IsFalse(shield.Overlaps(ownTag), "and clear of its name");
            var home = new PrisonMap(new PrisonConfig()).Home;
            Assert.IsFalse(shield.Overlaps(layout.You(home.X, home.Y, 60f * layout.Unit)), "and of the player's own tag when he is home");
            Assert.Greater(shield.W, 0f);
            Assert.LessOrEqual(height - layout.ButtonsHeight, layout.Button(0).Y + Eps, "every button is below the stick's reach");
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1600f, 2560f)]
        public void TheTwoHelpers_ShareTheRow(float width, float height)
        {
            var layout = new HomeLayout(width, height);
            Assert.IsTrue(layout.CoverTapHalf.Contains(layout.CoverFaceHalf));
            Assert.IsTrue(layout.TalkTapHalf.Contains(layout.TalkFaceHalf));
            Assert.IsFalse(layout.CoverFaceHalf.Overlaps(layout.TalkFaceHalf));
            Assert.LessOrEqual(layout.CoverTapHalf.Right, layout.TalkTapHalf.X + Eps);
            Assert.AreEqual(20f * layout.Unit, layout.TalkFaceHalf.X - layout.CoverFaceHalf.Right, Eps);
            foreach ((Box left, Box right, Box whole) in new[] { (layout.CoverFaceHalf, layout.TalkFaceHalf, layout.CoverFace), (layout.CoverTapHalf, layout.TalkTapHalf, layout.CoverTap) })
            {
                Assert.AreEqual((whole.X, whole.Y, whole.Bottom), (left.X, left.Y, left.Bottom));
                Assert.AreEqual((whole.Y, whole.Bottom), (right.Y, right.Bottom));
                Assert.AreEqual(whole.Right, right.Right, Eps);
            }
        }

        [Test]
        public void ThePiecesOfThePopupAndTheButtons_StayInside_AndApart()
        {
            var layout = new HomeLayout(1080f, 2400f);
            Stacked(new Box(0f, 0f, layout.Popup.W, layout.Popup.H), layout.PopupPicture, layout.PopupTitle, layout.PopupText, layout.PopupOk);
            Stacked(new Box(0f, 0f, layout.Note.W, layout.Note.H), layout.NoteTitle, layout.NoteMarks, layout.NoteText, layout.NoteOk);
            Stacked(new Box(0f, 0f, layout.ShortNote.W, layout.ShortNote.H), layout.ShortNoteTitle, layout.ShortNoteText, layout.ShortNoteOk);
            Stacked(new Box(0f, 0f, layout.Button(0).W, layout.Button(0).H), layout.EscapeLabel, layout.EscapeLevel);
            Stacked(new Box(0f, 0f, layout.Button(1).W, layout.Button(1).H), layout.ButtonIcon, layout.ButtonLabel);
        }

        static void Stacked(Box whole, params Box[] parts)
        {
            for (int i = 0; i < parts.Length; i++)
            {
                Assert.IsTrue(whole.Contains(parts[i]), "part " + i);
                if (i > 0) Assert.LessOrEqual(parts[i - 1].Bottom, parts[i].Y + Eps, "part " + i);
            }
        }

        [TestCase(1080f, 2400f, 0f, 0f)]
        [TestCase(1080f, 2400f, 90f, 60f)]
        [TestCase(1080f, 1920f, 0f, 0f)]
        [TestCase(1600f, 2560f, 0f, 40f)]
        public void TheCamera_ShowsThePrison_ExactlyInItsBlock(float width, float height, float cutout, float bar)
        {
            var layout = new HomeLayout(width, height - cutout - bar);
            CameraFrame frame = layout.Camera(width, height, 0f, bar);
            Box block = layout.Block;

            Assert.AreEqual(block.X, frame.ScreenX(PrisonPlan.X(0f), width, height), Eps);
            Assert.AreEqual(block.Right, frame.ScreenX(PrisonPlan.X(1080f), width, height), Eps);
            Assert.AreEqual(height - cutout - block.Y, frame.ScreenY(PrisonPlan.Y(192f), height), Eps);
            Assert.AreEqual(height - cutout - block.Bottom, frame.ScreenY(PrisonPlan.Y(1902f), height), Eps);
        }

        [Test]
        public void TheNames_SitInTheOuterCorners_AndYouOverThePlayer()
        {
            var layout = new HomeLayout(1080f, 2400f);
            Assert.AreEqual(40f, layout.Tag(2, 133f).X, Eps);
            Assert.AreEqual(566f, layout.Tag(2, 133f).Y, Eps);
            Assert.AreEqual(1040f, layout.Tag(3, 90f).Right, Eps);
            Assert.AreEqual(540f, layout.You(PrisonPlan.MapWidth / 2f, 10f, 46f).X + 40f, Eps);
            Assert.AreEqual(PrisonPlan.PixelY(10f) - 228f, layout.You(6.5f, 10f, 46f).Y, Eps);
            Assert.AreEqual(700f, PrisonPlan.PixelX(PrisonPlan.X(700f)), Eps);
            Assert.AreEqual(700f, PrisonPlan.PixelY(PrisonPlan.Y(700f)), Eps);
        }

        // Where the furniture, the props and the letters stand, from the concept's own cell drawing.
        [Test]
        public void ThePlacesInACell_AreTheConcepts()
        {
            Assert.AreEqual(18f, PrisonPlan.FrontHeight, Eps);
            Assert.AreEqual(102f, PrisonPlan.DoorwayHeight, Eps);
            Assert.AreEqual(54f, PrisonPlan.BedX(0), Eps);
            Assert.AreEqual(928f, PrisonPlan.BedX(1), Eps);
            Assert.AreEqual(388f, PrisonPlan.PropX(0), Eps);
            Assert.AreEqual(696f, PrisonPlan.PropX(1), Eps);
            Assert.AreEqual(232f + 116f, PrisonPlan.PropY(0), Eps);
            Assert.AreEqual(808f + 96f, PrisonPlan.LetterX(1), Eps, "right of a prisoner on the right");
            Assert.AreEqual(272f - 104f, PrisonPlan.LetterX(2), Eps, "left of a prisoner on the left");
            Assert.AreEqual(232f + 334f * 2f + 264f - 44f, PrisonPlan.LetterY(4), Eps);
            Assert.AreEqual(450f, PrisonPlan.BarsX(0) - PrisonPlan.BarsWidth / 2f, Eps);
            Assert.AreEqual(232f + 160f, PrisonPlan.DoorwayY(0), Eps);
        }

        // The popup's picture is the concept's 120x114 art box at 3.5 pixels per unit, with the figures' feet 31 units below its zero line.
        [Test]
        public void ThePopupsArt_IsMeasuredFromTheMiddleOfItsPicture()
        {
            var layout = new HomeLayout(1080f, 2400f);
            Assert.AreEqual(260f + 60f * HomeLayout.PopupArtUnit, layout.PopupArt(0f, 0f).X, Eps);
            Assert.AreEqual(50f + 56f * HomeLayout.PopupArtUnit, layout.PopupArt(0f, 0f).Y, Eps);
            Assert.AreEqual(layout.PopupArt(0f, 0f).X - 20f * HomeLayout.PopupArtUnit, layout.PopupArt(-20f, 0f).X, Eps);
            Assert.AreEqual(layout.PopupArt(0f, 0f).Y - 46f * HomeLayout.PopupArtUnit, layout.PopupArt(4f, -46f).Y, Eps);
            Assert.AreEqual(355f, layout.PopupArt(0f, HomeLayout.PopupFeetY).Y, 1f, "the concept's feet are 355 below the popup's top");
            Assert.IsTrue(layout.PopupPicture.Contains(layout.PopupArt(26f, HomeLayout.PopupFeetY)));
        }

        // The picture is the concept's and the rule is the map's; both must mean the same walls.
        [Test]
        public void TheDrawnPrison_IsTheMap()
        {
            var map = new PrisonMap(new PrisonConfig());
            Assert.AreEqual(PrisonPlan.MapWidth, map.Floor.Width);
            Assert.AreEqual(PrisonPlan.MapHeight, map.Floor.Height);
            for (int room = 0; room < PrisonMap.Rooms; room++)
            {
                float left = PrisonPlan.X(PrisonPlan.CellX(room));
                float top = PrisonPlan.Y(PrisonPlan.CellY(room));
                foreach (Vec2 at in new[] { map.Prisoner(room), map.Spot(room) })
                    Assert.IsTrue(at.X > left && at.X < left + PrisonPlan.Cells(PrisonPlan.CellWidth) && at.Y < top && at.Y > top - PrisonPlan.Cells(PrisonPlan.CellHeight), "room " + room);
                Assert.AreEqual(room, map.RoomAt(new Vec2(PrisonPlan.X(PrisonPlan.FeetX(room)), PrisonPlan.Y(PrisonPlan.FeetY(room)))));
                Assert.Less(Vec2.Distance(map.Prisoner(room), new Vec2(PrisonPlan.X(PrisonPlan.FeetX(room)), PrisonPlan.Y(PrisonPlan.FeetY(room)))), 0.5f, "drawn where he is met");
                Assert.AreEqual(map.Door(room).X, PrisonPlan.X(PrisonPlan.BarsX(room)), 0.05f, "the bars stand in the doorway's column");
                float gapTop = PrisonPlan.Y(PrisonPlan.CellY(room) + 160f);
                float gapBottom = PrisonPlan.Y(PrisonPlan.CellY(room) + 262f);
                Assert.That(map.Door(room).Y, Is.InRange(gapBottom, gapTop), "feet pass through the gap");
            }
            Assert.AreEqual(map.CorridorX + new PrisonConfig().corridorHalfWidth, PrisonPlan.X(610f), 0.05f, "he is safe from the bars on");
        }
    }
}
