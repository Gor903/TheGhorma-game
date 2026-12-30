using System;

namespace Hidden.Game
{
    // A rectangle with y down from the top left, as the concept measures.
    public readonly struct Box
    {
        const float Slack = 0.01f;

        public readonly float X;
        public readonly float Y;
        public readonly float W;
        public readonly float H;

        public Box(float x, float y, float w, float h)
        {
            X = x;
            Y = y;
            W = w;
            H = h;
        }

        public float Right => X + W;
        public float Bottom => Y + H;

        public bool Contains(Box o) => o.X >= X - Slack && o.Y >= Y - Slack && o.Right <= Right + Slack && o.Bottom <= Bottom + Slack;

        public bool Overlaps(Box o) => X < o.Right - Slack && o.X < Right - Slack && Y < o.Bottom - Slack && o.Y < Bottom - Slack;
    }

    // Where every piece of the shop goes for one screen size and number of tabs; the numbers are the concept's 1080x2400 pixels.
    public sealed class ShopLayout
    {
        // About a finger's width on a phone as wide as the concept; a canvas with fewer units across has bigger ones.
        const float MinTap = 120f;

        public const float TitleFont = 68f;
        public const float TabFont = 42f;
        public const float NameFont = 52f;
        public const float NoteFont = 36f;
        public const float ButtonFont = 60f;
        public const float MessageFont = 42f;
        public const float TabLine = 8f;
        public const float MessageLine = 6f;
        public const float CardBorder = 6f;
        public const float BalanceFont = 60f;
        public const float PackAmountFont = 56f;
        public const float PackPriceFont = 42f;
        // The bills drawn beside a number, in the concept's pixels.
        public const float BalanceBillWidth = 82f;
        public const float AmountBillWidth = 63f;
        public const float BillGap = 14f;
        public const float NameBillWidth = 76f;
        // The play mark's drawing is this many art units high.
        public const float PlayArtHeight = 15f;
        public const float AdTitleFont = 46f;
        public const float AdLeftFont = 36f;
        public const float AdAmountFont = 60f;
        // The ad button's group, in the concept's pixels: the play mark, the words, then for money the bill and the amount.
        public const float ActionPlayHeight = 56f;
        public const float ActionPlayWidth = 78f;
        public const float ActionGap = 22f;
        public const float ActionBillWidth = 79f;
        public const float ActionBillGap = 14f;
        // The play mark before "1 ad" on a card.
        public const float PriceIconHeight = 26f;
        public const float PriceIconGap = 10f;

        const float ConceptWidth = 1080f;
        const float ConceptHeight = 2400f;
        const float HeaderHeight = 192f;
        const float HeaderInset = 48f;
        const float BackSize = 64f;
        const float BackTapWidth = 148f;
        const float TitleWidth = 180f;
        const float MessageX = 330f;
        const float MessageY = 40f;
        const float MessageHeight = 92f;
        const float TabHeight = 124f;
        const float Side = 40f;
        const float GridTop = 32f;
        const float Gap = 24f;
        const float CardHeight = 374f;
        const int CardColumns = 3;
        const int CardRows = 2;
        const float ManyTop = 18f;
        const float ManyGap = 14f;
        const float ManyHeight = 260f;
        const float ManyPictureTop = 14f;
        const float ManyPictureHeight = 142f;
        const float ManyNameY = 158f;
        const float ManyPriceY = 200f;
        const float ManyLine = 40f;
        const float ManyTagWidth = 63f;
        const float ManyTagHeight = 40f;
        const float CardNameSize = 36f;
        const float CardPriceSize = 36f;
        const float CardTagSize = 30f;
        const float ManyNameSize = 35f;
        const float ManyPriceSize = 33f;
        const float ManyTagSize = 28f;
        // The strip left between the cards and the item name.
        const float GridBottom = 28f;
        const float PictureTop = 18f;
        const float PictureHeight = 226f;
        const float CardNameY = 248f;
        const float CardPriceY = 296f;
        const float CardLine = 42f;
        const float TagWidth = 68f;
        const float TagHeight = 46f;
        const float SpecialWidth = 128f;
        const float NameTop = 22f;
        const float NameHeight = 60f;
        const float NoteDrop = 7f;
        const float ButtonTop = 104f;
        const float ButtonHeight = 148f;
        const float RestoreTapHeight = 140f;
        const float RestoreTextTop = 26f;
        const float BalanceWidth = 440f;
        const float MessageGap = 24f;
        const int PackColumns = 2;
        const float AdTop = 28f;
        const float AdHeight = 180f;
        const float AdPlayX = 40f;
        const float AdPlayY = 44f;
        const float AdPlayWidth = 129f;
        const float AdPlayHeight = 92f;
        const float AdTextX = 201f;
        const float AdTitleY = 34f;
        const float AdTitleHeight = 56f;
        const float AdLeftY = 96f;
        const float AdLeftHeight = 44f;
        const float AdTextWidth = 480f;
        const float AdAmountX = 700f;
        const float AdAmountWidth = 260f;
        const float PackHeightUnderAd = 274f;
        const float PackTopUnderAd = 232f;
        const float PackPriceUp = 58f;
        const float PackPriceHeight = 48f;
        const float PackAmountUp = 122f;
        const float PackAmountHeight = 62f;
        // What a pack card keeps below its picture: the amount and the price.
        const float PackFooter = 148f;

        // The preview is drawn in the art's own units: 8 pixels each, x from the middle, feet near y 30.
        const float ArtPixels = 8f;
        const float ArtTop = -62f;
        const float ArtHeight = 107.5f;
        const float TurnX = 57f;
        const float TurnY = 34f;
        const float TurnSize = 12f;
        const float TurnTap = 150f;

        readonly float columnX;
        readonly int tabs;
        readonly bool adCard;
        readonly bool many;

        public float Unit { get; }
        public float SmallestTap { get; }
        public float ArtUnit => ArtPixels * Unit;
        public Box Header { get; }
        public Box Preview { get; }
        public Box TabBar { get; }
        public Box Grid { get; }
        public Box Bottom { get; }

        // Many cards means three rows of smaller ones in the same band. The ad card, when it is on, takes the top of the grid and the packs move down under it.
        public ShopLayout(float width, float height, int tabs, bool adCard = false, bool many = false)
        {
            this.many = many;
            this.tabs = tabs;
            this.adCard = adCard;
            Unit = Math.Min(width / ConceptWidth, height / ConceptHeight);
            SmallestTap = MinTap * Math.Min(1f, width / ConceptWidth);
            columnX = (width - ConceptWidth * Unit) / 2f;

            float header = HeaderHeight * Unit;
            float tabBar = Tappable(TabHeight);
            float grid = (GridTop + CardRows * CardHeight + (CardRows - 1) * Gap + GridBottom) * Unit;
            float bottom = ButtonTop * Unit + Tappable(ButtonHeight) + Tappable(RestoreTapHeight);
            // The preview takes what is left, so every other band keeps its proportions on any screen.
            float preview = height - header - tabBar - grid - bottom;

            Header = new Box(0f, 0f, width, header);
            Preview = new Box(0f, header, width, preview);
            TabBar = new Box(0f, Preview.Bottom, width, tabBar);
            Grid = new Box(0f, TabBar.Bottom, width, grid);
            Bottom = new Box(0f, Grid.Bottom, width, bottom);
        }

        public Box BackIcon => Column(HeaderInset, (HeaderHeight - BackSize) / 2f, BackSize, BackSize);
        public Box BackTap => new Box(Header.X + columnX, Header.Y, Tappable(BackTapWidth), Header.H);
        public Box Title => Column(BackTapWidth, 0f, TitleWidth, HeaderHeight);
        public Box Message => Column(MessageX, MessageY, ConceptWidth - HeaderInset - MessageX, MessageHeight);
        public Box Balance => Column(ConceptWidth - HeaderInset - BalanceWidth, 0f, BalanceWidth, HeaderHeight);

        // Where the balance stands the message ends, a little before it.
        public Box MessageBeside(float balanceLeft)
        {
            Box full = Message;
            return new Box(full.X, full.Y, Math.Max(0f, balanceLeft - MessageGap * Unit - full.X), full.H);
        }

        public Box Tab(int i) => new Box(TabBar.X + i * TabBar.W / tabs, TabBar.Y, TabBar.W / tabs, TabBar.H);

        public Box Card(int i)
        {
            float width = (ConceptWidth - 2f * Side - (CardColumns - 1) * Gap) / CardColumns;
            return Below(Grid, Side + i % CardColumns * (width + Gap), (many ? ManyTop : GridTop) + i / CardColumns * (many ? ManyHeight + ManyGap : CardHeight + Gap), width, many ? ManyHeight : CardHeight);
        }

        public Box AdCard => Below(Grid, Side, AdTop, ConceptWidth - 2f * Side, AdHeight);

        // The pieces of the ad card are measured from its corner.
        public Box AdPlay => InAd(AdPlayX, AdPlayY, AdPlayWidth, AdPlayHeight);
        public Box AdTitle => InAd(AdTextX, AdTitleY, AdTextWidth, AdTitleHeight);
        public Box AdLeft => InAd(AdTextX, AdLeftY, AdTextWidth, AdLeftHeight);
        // The amount ends here; the bill stands before it.
        public Box AdAmount => InAd(AdAmountX, 0f, AdAmountWidth, AdHeight);

        public Box PackCard(int i)
        {
            float width = (ConceptWidth - 2f * Side - (PackColumns - 1) * Gap) / PackColumns;
            float height = adCard ? PackHeightUnderAd : CardHeight;
            float top = adCard ? PackTopUnderAd : GridTop;
            return Below(Grid, Side + i % PackColumns * (width + Gap), top + i / PackColumns * (height + Gap), width, height);
        }

        // The pieces of a pack card are measured from its corner, like those of an item card.
        public Box PackPicture => InPack(CardBorder, PictureTop, PackCard(0).H / Unit - PackFooter);
        public Box PackAmount => InPack(CardBorder, PackCard(0).H / Unit - PackAmountUp, PackAmountHeight);
        public Box PackPrice => InPack(CardBorder, PackCard(0).H / Unit - PackPriceUp, PackPriceHeight);

        // The pieces of a card are measured from the card's own corner.
        public Box CardPicture => many ? InCard(CardBorder, ManyPictureTop, ManyPictureHeight) : InCard(CardBorder, PictureTop, PictureHeight);
        public Box CardName => many ? InCard(CardBorder, ManyNameY, ManyLine) : InCard(CardBorder, CardNameY, CardLine);
        public Box CardPrice => many ? InCard(CardBorder, ManyPriceY, ManyLine) : InCard(CardBorder, CardPriceY, CardLine);
        public Box CardTag => many ? InCorner(ManyTagWidth, ManyTagHeight) : InCorner(TagWidth, TagHeight);
        public float CardNameFont => many ? ManyNameSize : CardNameSize;
        public float CardPriceFont => many ? ManyPriceSize : CardPriceSize;
        public float CardTagFont => many ? ManyTagSize : CardTagSize;

        public Box CardSpecial => new Box(CardBorder * Unit, CardBorder * Unit, SpecialWidth * Unit, (many ? ManyTagHeight : TagHeight) * Unit);
        // The special tag is wide enough to reach the drawing, so there the picture starts under it.
        public Box CardPictureUnderSpecial => new Box(CardPicture.X, CardSpecial.Bottom, CardPicture.W, CardPicture.Bottom - CardSpecial.Bottom);

        public Box ItemName => Below(Bottom, Side, NameTop, ConceptWidth - 2f * Side, NameHeight);
        // Lower than the name's box, so the two sizes of text share a baseline.
        public Box Note => Below(Bottom, Side, NameTop + NoteDrop, ConceptWidth - 2f * Side, NameHeight);
        public Box Button => new Box(Bottom.X + columnX + Side * Unit, Bottom.Y + ButtonTop * Unit, (ConceptWidth - 2f * Side) * Unit, Tappable(ButtonHeight));
        public Box RestoreTap => new Box(Button.X, Button.Bottom, Button.W, Tappable(RestoreTapHeight));
        public Box RestoreText => new Box(Button.X, Button.Bottom + RestoreTextTop * Unit, Button.W, CardLine * Unit);

        public Box TurnLeft => Turn(-1f, TurnSize * ArtUnit);
        public Box TurnRight => Turn(1f, TurnSize * ArtUnit);
        public Box TurnLeftTap => Turn(-1f, TurnTap * Unit);
        public Box TurnRightTap => Turn(1f, TurnTap * Unit);

        // From the art's coordinates to a box inside the preview; a short screen loses wall at the top, a tall one gains on both sides.
        public Box Art(float x0, float y0, float x1, float y1)
        {
            float spare = Preview.H - ArtHeight * ArtUnit;
            float top = spare > 0f ? spare / 2f : spare;
            return new Box(Preview.W / 2f + x0 * ArtUnit, top + (y0 - ArtTop) * ArtUnit, (x1 - x0) * ArtUnit, (y1 - y0) * ArtUnit);
        }

        Box Turn(float side, float size)
        {
            Box at = Art(side * TurnX, TurnY, side * TurnX, TurnY);
            return new Box(Preview.X + at.X - size / 2f, Preview.Y + at.Y - size / 2f, size, size);
        }

        // The middle column keeps the concept's width on a tablet, where the bands are wider.
        Box Column(float x, float y, float w, float h) => new Box(columnX + x * Unit, y * Unit, w * Unit, h * Unit);

        Box Below(Box band, float x, float y, float w, float h) => new Box(columnX + x * Unit, band.Y + y * Unit, w * Unit, h * Unit);

        Box InAd(float x, float y, float w, float h) => new Box(x * Unit, y * Unit, w * Unit, h * Unit);

        Box InCorner(float w, float h) => new Box(Card(0).W - (CardBorder + w) * Unit, CardBorder * Unit, w * Unit, h * Unit);

        Box InPack(float x, float y, float h) => new Box(x * Unit, y * Unit, PackCard(0).W - 2f * x * Unit, h * Unit);

        Box InCard(float x, float y, float h) => new Box(x * Unit, y * Unit, Card(0).W - 2f * x * Unit, h * Unit);

        float Tappable(float conceptSize) => Math.Max(conceptSize * Unit, SmallestTap);
    }
}
