namespace Hidden.Game
{
    // The screen of a prisoner who lets nobody in: his cell on the left, its open door, and the hall on the right.
    public sealed class PeaceLayout : TalkLayout
    {
        // Where the two stand, and where the player lands when he is thrown.
        public const float HimX = 225f;
        public const float YouX = 540f;
        public const float LandX = 850f;
        // How far his legs and hands reach to each side once he sits.
        public const float ThrownHalfWidth = 190f;
        public const int BarCount = 11;
        public const int StreakCount = 4;
        public const float NoteFont = 44f;
        public const float GiftBillHeight = 52f;
        public const float GiftGap = 22f;
        public const float PropUnit = 4.6f;
        // Pixels per unit of the star's drawing, and the gift's size next to the hands that hold it.
        public const float StarUnit = 1.07f;
        public const float PresentShare = 0.6f;
        // The gift stands on the hand, this many art units over its middle.
        public const float PresentUp = 5f;

        const float FeetY = 960f;
        const float FloorY = 940f;
        const float FloorHeight = 180f;
        const float CeilingY = 192f;
        const float SkirtingY = 910f;
        const float BarsX = 645f;
        const float BarsWidth = 39f;
        const float DoorwayY = 560f;
        const float HallX = BarsX + BarsWidth;
        const float LampX = 881f;
        const float LampY = 332f;
        const float LampWidth = 82f;
        const float LampHeight = 20f;
        const float LightWidth = 274f;

        public const float LightTopShare = LampWidth / LightWidth;

        public PeaceLayout(float width, float height) : base(width, height, FloorY, FloorHeight, FeetY, 7f, 1130f, 252f, HimX) { }

        // Anyone's feet, light and shadow at a place on the floor.
        public Box FeetAt(float x) => At(x, FeetY, 0f, 0f);
        public Box SpotAt(float x) => Under(x, SpotHalfWidth, SpotHalfHeight);
        public Box ShadowAt(float x) => Under(x, ShadowHalfWidth, ShadowHalfHeight);

        public Box Window => At(150f, 330f, 0f, 0f);
        public Box Prop => At(505f, 560f, 0f, 0f);

        public Box HallWall => ToTheEdge(HallX, CeilingY, SkirtingY - CeilingY);
        public Box HallSkirting => ToTheEdge(HallX, SkirtingY, FloorY - SkirtingY);
        public Box HallFloor => ToTheEdge(HallX, FloorY, FloorHeight);
        // The bars over the open door, seen from their end.
        public Box Bars => At(BarsX, CeilingY, BarsWidth, DoorwayY - CeilingY);
        public Box Bar(int i) => At(BarsX + 4.5f, CeilingY + 12f + 33f * i, 30f, 14f);
        public Box Doorway => At(BarsX, DoorwayY, BarsWidth, FloorY - DoorwayY);
        public Box Lamp => At(LampX, LampY, LampWidth, LampHeight);
        public Box Light => At(LampX + (LampWidth - LightWidth) / 2f, LampY + LampHeight, LightWidth, FloorY - LampY - LampHeight);

        // The lines behind the player while he flies, from the floor under him.
        public Box Streak(int i, float x) => At(x - 225f - 21f * i, FeetY - 300f + 51f * i, 90f, 6f);
        // The dust on one side of where he landed; it spreads and thins as less of it is left.
        public Box Dust(float side, float x, float left)
        {
            float halfWidth = 6f + 21f * left;
            float halfHeight = 4.5f + 13.5f * left;
            return At(x + side * (130f + 60f * (1f - left)) - halfWidth, FeetY + 6f - halfHeight, 2f * halfWidth, 2f * halfHeight);
        }

        public Box Note => At(Side, 1440f, Inner, 130f);
        public Box Gift => Button(240f);
        public Box Work => Button(70f);
    }
}
