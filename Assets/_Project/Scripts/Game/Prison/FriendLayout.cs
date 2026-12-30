namespace Hidden.Game
{
    // The screen of a friend who has something to give or to tell.
    public sealed class FriendLayout : TalkLayout
    {
        public const float NoteFont = 44f;
        public const float RowFont = 48f;
        public const float RulesFont = 42f;
        public const float IconPixels = 110f;
        public const float IconArtUnits = 48f;
        public const float PropUnit = 7.2f;
        public const int Slots = 3;

        const float Pad = 30f;
        const float RowHeight = 158f;
        const float RowTextX = 166f;
        const float LowestSlot = 70f;
        const float SlotPitch = 170f;

        public FriendLayout(float width, float height) : base(width, height, 940f, 180f, 942f, 8f, 1130f, 252f) { }

        public Box Window => At(220f, 385f, 0f, 0f);
        public Box Prop => At(880f, 700f, 0f, 0f);

        public Box Note => At(Side, 1412f, Inner, 150f);
        public Box Row => At(Side, 1590f, Inner, RowHeight);
        // In the place of the note, the row and the highest button.
        public Box Rules => At(Side, 1412f, Inner, 560f);
        public Box RowIcon => Inside(Pad, (RowHeight - IconPixels) / 2f, IconPixels, IconPixels);
        public Box RowText => Inside(RowTextX, 0f, Inner - RowTextX - Pad, RowHeight);

        // The buttons are stacked from the lowest one up, so with fewer of them none hangs in the air.
        public Box Slot(int fromBottom) => Button(LowestSlot + SlotPitch * fromBottom);
    }
}
