using System;
using static Hidden.Game.MoodKeys;

namespace Hidden.Game
{
    // An angry prisoner throws the player out: he steps up, grabs him, shakes him and shoves him through the door, where he lands sitting.
    public static class ThrowPlay
    {
        public const float End = 2.8f;
        public const int StarCount = 3;

        const float GrabAt = 0.15f;
        const float LetGoAt = 0.75f;
        const float FlyAt = 1.08f;
        const float FlySeconds = 0.55f;
        const float SitAt = 1.5f;
        const float LandAt = 1.6f;
        const float StarsAt = 1.68f;
        const float DizzyAt = 2.2f;
        // The shares of the flight in which the lines behind him appear, once he is clear of the other man.
        const float StreaksFrom = 0.15f;
        const float StreaksFull = 0.4f;
        // How far he goes in each part, in the concept's pixels.
        const float StepUp = 90f;
        const float Dragged = 15f;
        const float Lunge = 68f;
        const float FollowOut = 62f;
        const float FlightUnits = 26f;
        const float SitUnits = 25f;
        const float FlightRoll = 34f;
        const float SeatedRoll = 4f;
        const float ShakeUnits = 1.5f;
        const float ShakeSpeed = 60f;
        const float DizzyDegrees = 5f;
        const float DizzySpeed = 5f;
        // The stars' ellipse is in art units from his feet.
        const float StarAcross = 11.3f;
        const float StarDown = 3f;
        const float StarHeight = 46.7f;
        const float StarSpeed = 4f;
        const float StarApart = 2.1f;

        static readonly MoodPose Hanging = MoodPlay.Rest(MoodPlay.Plain);

        static readonly MoodKeys HisKeys = new MoodKeys(
            (0f, Crossed()),
            (GrabAt, Angry(Hanging.LeftX, Hanging.LeftY, 33f, 62f, 0.9f, 4f)),
            (LetGoAt, Angry(Hanging.LeftX, Hanging.LeftY, 33f, 60f, 0.8f, 4f)),
            (1f, Angry(-4f, 50f, 6f, 52f, 0f, -9f)),
            (1.15f, Angry(20f, 48f, 34f, 50f, 1f, 16f)),
            (1.55f, Angry(18f, 46f, 32f, 48f, 0.3f, 12f)),
            (1.95f, Angry(Hanging.LeftX, Hanging.LeftY, Hanging.RightX, Hanging.RightY, 0f, 0f)),
            (2.3f, Crossed()));

        public static MoodPose Him(float t)
        {
            MoodPose pose = HisKeys.At(t);
            pose.Shake = ShakeUnits * (float)Math.Sin(ShakeSpeed * t) * Between(t, 0.05f, GrabAt) * (1f - Between(t, LetGoAt - 0.1f, LetGoAt));
            return pose;
        }

        public static float HimX(float t) => PeaceLayout.HimX + StepUp * Between(t, 0f, GrabAt) + Dragged * Between(t, GrabAt, LetGoAt)
            + Lunge * Between(t, LetGoAt, 1.1f) + FollowOut * Between(t, 1.65f, 2.3f);

        public static MoodPose You(float t)
        {
            float u = Flight(t);
            float grabbed = Between(t, GrabAt, 0.4f);
            float thrown = Between(t, FlyAt, 1.3f);
            float landed = Between(t, LandAt, LandAt + 0.12f);
            float sit = Between(t, SitAt, SitAt + 0.15f);
            // While he is held, the arm on the other man's side stays low, or it would lie across that man's face.
            float left = Mix(Mix(Mix(Hanging.LeftX, -24f, grabbed), -20f, thrown), -19f, landed);
            float leftUp = Mix(Mix(Mix(Hanging.LeftY, 42f, grabbed), 67f, thrown), 32f, landed);
            float right = Mix(Mix(Mix(Hanging.RightX, 30f, grabbed), 20f, thrown), 19f, landed);
            float rightUp = Mix(Mix(Mix(Hanging.RightY, 62f, grabbed), 67f, thrown), 32f, landed);
            return new MoodPose
            {
                LeftX = left, LeftY = leftUp, RightX = right, RightY = rightUp, Sit = sit, Arms = true,
                Lift = FlightUnits * 4f * u * (1f - u) - SitUnits * sit,
                Roll = FlightRoll * (float)Math.Sin(Math.PI * u) * (1f - landed) + SeatedRoll * u,
                Tilt = DizzyDegrees * (float)Math.Sin(DizzySpeed * t) * Between(t, DizzyAt, DizzyAt + 0.2f),
            };
        }

        public static float YouX(float t) => Mix(PeaceLayout.YouX, PeaceLayout.LandX, Flight(t));

        // From the grab on he wears a frightened face.
        public static bool Scared(float t) => t >= GrabAt;

        // How strong the lines behind him are while he flies.
        public static float Streaks(float t)
        {
            float u = Flight(t);
            return u > 0f && u < 1f ? Between(u, StreaksFrom, StreaksFull) * (1f - Between(t, SitAt, FlyAt + FlySeconds)) : 0f;
        }

        // How much of the dust is left after he lands.
        public static float Dust(float t) => Flight(t) < 1f ? 0f : 1f - Between(t, LandAt, LandAt + 0.4f);

        // Where a star is around his head, in art units from the floor under him; false before he sits.
        public static bool Star(int i, float t, out float x, out float y)
        {
            float angle = StarSpeed * t + StarApart * i;
            x = StarAcross * (float)Math.Cos(angle);
            y = StarHeight - StarDown * (float)Math.Sin(angle);
            return t >= StarsAt;
        }

        static float Flight(float t) => Math.Min(1f, Math.Max(0f, (t - FlyAt) / FlySeconds));

        static float Mix(float a, float b, float u) => a + (b - a) * u;

        static MoodPose Crossed()
        {
            MoodPose pose = MoodPlay.Rest(0);
            pose.LookX = 1f;
            return pose;
        }

        static MoodPose Angry(float leftX, float leftY, float rightX, float rightY, float open, float lean)
        {
            MoodPose pose = Crossed();
            pose.LeftX = leftX;
            pose.LeftY = leftY;
            pose.RightX = rightX;
            pose.RightY = rightY;
            pose.Open = open;
            pose.Lean = lean;
            return pose;
        }
    }
}
