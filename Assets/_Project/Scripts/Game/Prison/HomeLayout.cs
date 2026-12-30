using System;

namespace Hidden.Game
{
    // Where the home screen's parts go inside the safe area, y down from its top left; the numbers are the concept's 1080x2400 pixels.
    public sealed class HomeLayout
    {
        public const int Buttons = 4;
        public const float TitleFont = 68f;
        public const float BalanceFont = 60f;
        public const float HintFont = 40f;
        public const float EscapeFont = 54f;
        public const float LevelFont = 34f;
        public const float ButtonFont = 42f;
        public const float TagFont = 34f;
        public const float CoverFont = 42f;
        public const float IconPixels = 110f;
        public const float IconArtUnits = 48f;
        public const float PopupTitleFont = 64f;
        public const float PopupTextFont = 42f;
        public const float PopupOkFont = 60f;
        // The popup's picture is drawn at this many pixels per art unit, with its middle here.
        public const float PopupArtUnit = 3.5f;
        // Where the figures' feet are in the popup's art, and how far each arm swings out to its side (positive is toward the screen's right).
        public const float PopupFeetY = 31f;
        public const float PopupGuardNearTurn = -10f;
        public const float PopupGuardFarTurn = 62f;
        public const float PopupPlayerNearTurn = -20f;
        public const float PopupPlayerFarTurn = 20f;
        // The five marks in the note are drawn this many times the size of those in a cell.
        public const float NoteMarkScale = 3f;
        public const float BadgeNameFont = 40f;
        public const float BadgePayFont = 28f;
        public const float PopFont = 44f;
        // The dark line around a pop, as a share of its font; half of it shows outside the letters.
        public const float PopEdge = 0.2f;
        // The five marks of a cell: each one's size, the step between them and the gap to the name tag.
        public const float MarkWidth = 26f;
        public const float MarkHeight = 17f;
        public const float MarkPitch = 32f;
        // The gift sign's size, and the art units that fill it.
        public const float GiftSize = 36f;
        public const float GiftArtUnits = 30f;

        const float ConceptWidth = 1080f;
        const float ConceptHeight = 2400f;
        const float HeaderHeight = 192f;
        const float HeaderInset = 48f;
        const float TitleWidth = 230f;
        const float BalanceWidth = 380f;
        const float Side = 40f;
        const float FooterHeight = 498f;
        const float HintAboveBottom = 480f;
        const float HintHeight = 90f;
        const float CoverFaceAboveBottom = 388f;
        const float CoverFaceHeight = 84f;
        const float CoverTapAboveBottom = 420f;
        const float CoverTapHeight = 132f;
        const float HelperGap = 20f;
        const float HelperHalf = 490f;
        const float ButtonBottom = 48f;
        const float ButtonHeight = 240f;
        const float ButtonGap = 18f;
        const float EscapeShare = 1.25f;
        const float TagHeight = 46f;
        const float TagPadding = 17f;
        const float YouAboveFeet = 228f;
        const float SpeechDown = 46f;
        const float SpeechInset = 6f;
        const float SpeechLean = 10f;
        const float MarkTop = 14.5f;
        const float MarkGap = 18f;
        const float GiftGap = 12f;
        const float ShieldWidth = 50f;
        const float ShieldHeight = 61f;
        const float ShieldEdge = 6f;
        const float ShieldGap = 10f;
        const float Diagonal = 1.41421356f;
        const float PopWidth = 300f;
        const float PopHeight = 60f;
        const float PopStart = 250f;
        const float PopRise = 60f;
        // The rise is done before the pop's life is, so it hangs there while it fades.
        const float PopRiseSpeed = 1.3f;
        const float PopupX = 70f;
        const float PopupY = 640f;
        const float PopupWidth = 940f;
        const float PopupHeight = 900f;
        const float NoteY = 610f;
        const float NoteHeight = 1060f;
        const float ShortNoteY = 1050f;
        const float ShortNoteHeight = 620f;
        const float PopupInset = 60f;
        // The popup's art box is 120 units wide and starts 56 above the figures' feet.
        const float PopupArtHalfWidth = 60f;
        const float PopupArtAboveFeet = 56f;

        readonly float width;
        readonly float height;
        readonly float columnX;

        public float Unit { get; }

        public HomeLayout(float width, float height)
        {
            this.width = width;
            this.height = height;
            Unit = Math.Min(width / ConceptWidth, height / ConceptHeight);
            columnX = (width - ConceptWidth * Unit) / 2f;
        }

        public Box Header => new Box(0f, 0f, width, HeaderHeight * Unit);
        public Box Title => At(HeaderInset, 0f, TitleWidth, HeaderHeight);
        public Box Balance => At(ConceptWidth - HeaderInset - BalanceWidth, 0f, BalanceWidth, HeaderHeight);

        // Rank star, rank name and what it pays, between the title and the balance.
        public Box BadgeStar => At(296f, 68f, 56f, 56f);
        public Box BadgeName => At(366f, 46f, 274f, 54f);
        public Box BadgePay => At(366f, 102f, 274f, 42f);

        // The prison itself; a tall screen's spare height is split above and below it.
        public Box Block
        {
            get
            {
                float spare = height - (HeaderHeight + PrisonPlan.BlockHeight + FooterHeight) * Unit;
                return new Box(columnX, HeaderHeight * Unit + spare / 2f, PrisonPlan.BlockWidth * Unit, PrisonPlan.BlockHeight * Unit);
            }
        }

        // The board camera that puts the map's middle in the middle of the block; safe is the safe area's bottom left in screen pixels.
        public CameraFrame Camera(float screenWidth, float screenHeight, float safeX, float safeY)
        {
            float perCell = PrisonPlan.PixelsPerCell * Unit;
            Box block = Block;
            float x = safeX + block.X + block.W / 2f;
            float y = safeY + height - block.Y - block.H / 2f;
            return new CameraFrame(screenHeight / (2f * perCell), PrisonPlan.MapWidth / 2f + (screenWidth / 2f - x) / perCell,
                PrisonPlan.MapHeight / 2f + (screenHeight / 2f - y) / perCell);
        }

        // A name in the outer top corner of a cell.
        public Box Tag(int room, float textWidth)
        {
            float w = textWidth + 2f * TagPadding * Unit;
            float x = Block.X + PrisonPlan.CellX(room) * Unit;
            if (!PrisonPlan.OnTheLeft(room)) x += PrisonPlan.CellWidth * Unit - w;
            return new Box(x, InBlock(PrisonPlan.CellY(room)), w, TagHeight * Unit);
        }

        // A cell's five marks beside its name tag, on the tag's inner side; the player's own cell has none.
        public Box Marks(int room, float tagTextWidth)
        {
            if (room == 0) return new Box(0f, 0f, 0f, 0f);
            Box tag = Tag(room, tagTextWidth);
            float w = ((TrustMarks.Count - 1) * MarkPitch + MarkWidth) * Unit;
            float x = PrisonPlan.OnTheLeft(room) ? tag.Right + MarkGap * Unit : tag.X - MarkGap * Unit - w;
            return new Box(x, InBlock(PrisonPlan.CellY(room) + MarkTop), w, MarkHeight * Unit);
        }

        // The shield by his bars while nobody tells the guard, clear of both tags in his cell.
        public Box Shield => new Box(Block.X + (PrisonPlan.CellX(0) + PrisonPlan.CellWidth - ShieldGap - ShieldWidth) * Unit, InBlock(PrisonPlan.CellY(0)), ShieldWidth * Unit, ShieldHeight * Unit);

        // Its flat top, and the square that hangs from its corner under it; the face lies inside the edge, and both are measured from the shield's own corner.
        public Box ShieldTop(bool face)
        {
            float inset = face ? ShieldEdge : 0f;
            return new Box(inset * Unit, inset * Unit, (ShieldWidth - 2f * inset) * Unit, (Shoulder(inset) - inset) * Unit);
        }

        public Box ShieldTip(bool face)
        {
            float inset = face ? ShieldEdge : 0f;
            float half = ShieldWidth / 2f - inset;
            float side = half * Diagonal * Unit;
            return new Box(ShieldWidth / 2f * Unit, (Shoulder(inset) - half) * Unit, side, side);
        }

        // Moved up a little for the face, so its edge is as wide along the slopes as along the sides.
        static float Shoulder(float inset) => ShieldHeight - ShieldWidth / 2f - inset * (Diagonal - 1f);

        // A +1 or -1 that floats up from a prisoner's feet to his waist, u from 0 to 1 over its life; higher up are his face, his name and his marks.
        public Box Pop(int room, float u)
        {
            float rise = Math.Min(1f, u * PopRiseSpeed);
            float lift = rise * rise * (3f - 2f * rise);
            float x = Block.X + PrisonPlan.FeetX(room) * Unit - PopWidth * Unit / 2f;
            return new Box(x, InBlock(PrisonPlan.CellY(room) + PopStart - PopRise * lift) - PopHeight * Unit / 2f, PopWidth * Unit, PopHeight * Unit);
        }

        // What a prisoner at his bars says, between his marks and his head, against the cell's side with the bars.
        public Box Speech(int room, float textWidth)
        {
            float w = textWidth + 2f * TagPadding * Unit;
            float x = Block.X + PrisonPlan.CellX(room) * Unit;
            x += PrisonPlan.OnTheLeft(room) ? (PrisonPlan.CellWidth - SpeechInset) * Unit - w : SpeechInset * Unit;
            return new Box(x, InBlock(PrisonPlan.CellY(room) + SpeechDown), w, TagHeight * Unit);
        }

        // Over his head, which leans to the bars.
        public float SpeechTailX(int room) => Block.X + (PrisonPlan.BarsStandX(room) + (PrisonPlan.OnTheLeft(room) ? SpeechLean : -SpeechLean)) * Unit;

        // A friend's gift sign, past the far end of his marks' frame, away from the tag.
        public Box Gift(int room, float tagTextWidth)
        {
            Box row = Marks(room, tagTextWidth);
            float reach = (TrustMarks.FramePad + GiftGap) * Unit;
            float size = GiftSize * Unit;
            float x = PrisonPlan.OnTheLeft(room) ? row.Right + reach : row.X - reach - size;
            return new Box(x, row.Y + row.H / 2f - size / 2f, size, size);
        }

        // Over the head of a player whose feet are at this place on the map.
        public Box You(float x, float y, float textWidth)
        {
            float w = textWidth + 2f * TagPadding * Unit;
            return new Box(Block.X + PrisonPlan.PixelX(x) * Unit - w / 2f, InBlock(PrisonPlan.PixelY(y) - YouAboveFeet), w, TagHeight * Unit);
        }

        float InBlock(float px) => Block.Y + (px - PrisonPlan.BlockY) * Unit;

        public Box Hint => Bottom(Side, ConceptWidth - 2f * Side, HintAboveBottom, HintHeight);

        // Escape first and widest, then the jobs, the escape kit and the shop.
        public Box Button(int i)
        {
            float share = (ConceptWidth - 2f * Side - (Buttons - 1) * ButtonGap) / (EscapeShare + Buttons - 1);
            float x = i == 0 ? Side : Side + EscapeShare * share + ButtonGap + (i - 1) * (share + ButtonGap);
            return Bottom(x, i == 0 ? EscapeShare * share : share, ButtonBottom + ButtonHeight, ButtonHeight);
        }

        // From the safe area's bottom up to here a finger presses a button, never the stick.
        public float ButtonsHeight => (ButtonBottom + ButtonHeight) * Unit;

        // Between the hint and the four buttons; the tap area is taller than its drawing.
        public Box CoverFace => Bottom(Side, ConceptWidth - 2f * Side, CoverFaceAboveBottom, CoverFaceHeight);
        public Box CoverTap => Bottom(Side, ConceptWidth - 2f * Side, CoverTapAboveBottom, CoverTapHeight);

        // Asking for help and talking share the row when both are there: help on the left, the talk on the right.
        public Box CoverFaceHalf => Bottom(Side, HelperHalf, CoverFaceAboveBottom, CoverFaceHeight);
        public Box TalkFaceHalf => Bottom(Side + HelperHalf + HelperGap, HelperHalf, CoverFaceAboveBottom, CoverFaceHeight);
        public Box CoverTapHalf => Bottom(Side, HelperHalf + HelperGap / 2f, CoverTapAboveBottom, CoverTapHeight);
        public Box TalkTapHalf => Bottom(Side + HelperHalf + HelperGap / 2f, HelperHalf + HelperGap / 2f, CoverTapAboveBottom, CoverTapHeight);

        // ButtonsHeight while that row has a button.
        public float CoverHeight => CoverTapAboveBottom * Unit;

        // The pieces of a button are measured from the button's own corner.
        public Box EscapeLabel => InButton(0, 62f, 70f);
        public Box EscapeLevel => InButton(0, 138f, 48f);
        public Box ButtonIcon => InButton(1, 28f, IconPixels);
        public Box ButtonLabel => InButton(1, 154f, 60f);

        // On a dim cover over the whole screen; the concept's place is measured from the middle of its 2400 pixels.
        public Box Popup => new Box(columnX + PopupX * Unit, (height - ConceptHeight * Unit) / 2f + PopupY * Unit, PopupWidth * Unit, PopupHeight * Unit);
        // The pieces of the popup are measured from its own corner.
        public Box PopupPicture => InPopup(260f, 50f, 420f, 400f);
        // A point of the picture's art, in art units from the feet's middle; the box has no size.
        public Box PopupArt(float x, float y) => new Box(PopupPicture.X + (PopupArtHalfWidth + x) * PopupArtUnit * Unit,
            PopupPicture.Y + (PopupArtAboveFeet + y) * PopupArtUnit * Unit, 0f, 0f);
        public Box PopupTitle => InPopup(PopupInset, 470f, PopupWidth - 2f * PopupInset, 80f);
        public Box PopupText => InPopup(PopupInset, 560f, PopupWidth - 2f * PopupInset, 156f);
        public Box PopupOk => InPopup(50f, 726f, PopupWidth - 100f, 130f);

        // The note over the popup's place, on its own box; its pieces are measured from its corner.
        public Box Note => new Box(columnX + PopupX * Unit, (height - ConceptHeight * Unit) / 2f + NoteY * Unit, PopupWidth * Unit, NoteHeight * Unit);
        public Box NoteTitle => InPopup(PopupInset, 44f, PopupWidth - 2f * PopupInset, 80f);
        public Box NoteMarks
        {
            get
            {
                float w = ((TrustMarks.Count - 1) * MarkPitch + MarkWidth) * NoteMarkScale;
                return InPopup((PopupWidth - w) / 2f, 150f, w, MarkHeight * NoteMarkScale);
            }
        }
        public Box NoteText => InPopup(PopupInset, 226f, PopupWidth - 2f * PopupInset, 640f);
        public Box NoteOk => InPopup(50f, 886f, PopupWidth - 100f, 130f);

        // A note of a few lines, lower down so its OK is where the long one's is.
        public Box ShortNote => new Box(columnX + PopupX * Unit, (height - ConceptHeight * Unit) / 2f + ShortNoteY * Unit, PopupWidth * Unit, ShortNoteHeight * Unit);
        public Box ShortNoteTitle => NoteTitle;
        public Box ShortNoteText => InPopup(PopupInset, 140f, PopupWidth - 2f * PopupInset, 290f);
        public Box ShortNoteOk => InPopup(50f, 446f, PopupWidth - 100f, 130f);

        Box InPopup(float x, float y, float w, float h) => new Box(x * Unit, y * Unit, w * Unit, h * Unit);

        Box InButton(int i, float y, float h)
        {
            float inset = 8f * Unit;
            return new Box(inset, y * Unit, Button(i).W - 2f * inset, h * Unit);
        }

        Box Bottom(float x, float w, float topAboveBottom, float h) => new Box(columnX + x * Unit, height - topAboveBottom * Unit, w * Unit, h * Unit);

        Box At(float x, float y, float w, float h) => new Box(columnX + x * Unit, y * Unit, w * Unit, h * Unit);
    }
}
