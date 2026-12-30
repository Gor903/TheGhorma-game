namespace Hidden.Game
{
    // The player holds out a gift; the angry prisoner uncrosses his arms, takes it and is glad.
    public static class GivePlay
    {
        public const float End = 2.4f;
        // When he says yes and his trust is seen to grow.
        public const float AnswerAt = 1.1f;

        const float TakeAt = 0.3f;
        const float TakenAt = 0.6f;

        static readonly MoodPose Hanging = MoodPlay.Rest(MoodPlay.Plain);

        static readonly MoodKeys HisKeys = new MoodKeys(
            (0f, Pose(MoodPlay.Rest(0), 0.4f, -0.4f, 1f, 0.5f)),
            (TakenAt, Pose(Hands(Hanging.LeftX, Hanging.LeftY, 24f, 46f), 0.1f, 0f, 1f, 0.5f)),
            (1f, Pose(Hands(-7f, 37f, 6f, 37f), 0f, 0.3f, 0.2f, 0.8f)),
            (1.5f, Pose(Hands(-7f, 37f, 6f, 37f), -0.2f, 0.9f, 0.6f, 0f)));

        // The arm on the side of the prisoner is held out until he has the gift.
        static readonly MoodKeys YourKeys = new MoodKeys(
            (0f, Hanging),
            (0.15f, Hands(-30f, 39f, Hanging.RightX, Hanging.RightY)),
            (TakenAt, Hands(-30f, 39f, Hanging.RightX, Hanging.RightY)),
            (0.85f, Hanging));

        public static MoodPose Him(float t) => HisKeys.At(t);

        public static MoodPose You(float t) => YourKeys.At(t);

        // The gift's way from the player's hand, at 0, to his, at 1.
        public static float Passed(float t) => MoodKeys.Between(t, TakeAt, TakenAt);

        static MoodPose Hands(float leftX, float leftY, float rightX, float rightY) =>
            new MoodPose { LeftX = leftX, LeftY = leftY, RightX = rightX, RightY = rightY, Arms = true };

        static MoodPose Pose(MoodPose hands, float brow, float smile, float lookX, float lookY)
        {
            hands.Brow = brow;
            hands.Smile = smile;
            hands.LookX = lookX;
            hands.LookY = lookY;
            return hands;
        }
    }
}
