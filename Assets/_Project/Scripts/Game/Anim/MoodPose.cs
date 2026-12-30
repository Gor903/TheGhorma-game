namespace Hidden.Game
{
    // One instant of a feeling: hands in art units from the tops of his soles, y up, and turns in degrees clockwise on the screen.
    public struct MoodPose
    {
        // By the side of the screen, not his own left and right.
        public float LeftX;
        public float LeftY;
        public float RightX;
        public float RightY;
        // Full anger is 1 and full worry is -1.
        public float Brow;
        public float Smile;
        public float Open;
        public float LookX;
        // Positive is down.
        public float LookY;
        public float Tilt;
        public float Lift;
        public float Lean;
        public float Roll;
        public float Shake;
        public float Sit;
        // False leaves the arms to whoever draws him, and only the face is moved.
        public bool Arms;

        public static MoodPose Lerp(in MoodPose a, in MoodPose b, float u) => new MoodPose
        {
            LeftX = Mix(a.LeftX, b.LeftX, u), LeftY = Mix(a.LeftY, b.LeftY, u), RightX = Mix(a.RightX, b.RightX, u), RightY = Mix(a.RightY, b.RightY, u),
            Brow = Mix(a.Brow, b.Brow, u), Smile = Mix(a.Smile, b.Smile, u), Open = Mix(a.Open, b.Open, u),
            LookX = Mix(a.LookX, b.LookX, u), LookY = Mix(a.LookY, b.LookY, u), Tilt = Mix(a.Tilt, b.Tilt, u), Lift = Mix(a.Lift, b.Lift, u),
            Lean = Mix(a.Lean, b.Lean, u), Roll = Mix(a.Roll, b.Roll, u), Shake = Mix(a.Shake, b.Shake, u), Sit = Mix(a.Sit, b.Sit, u),
            Arms = u < 0.5f ? a.Arms : b.Arms,
        };

        static float Mix(float a, float b, float u) => a + (b - a) * u;
    }
}
