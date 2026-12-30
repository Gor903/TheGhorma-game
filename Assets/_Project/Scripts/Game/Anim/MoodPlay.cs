using System;

namespace Hidden.Game
{
    // How each step of trust looks on a man, the only place that says so; a friend waves now and then and a brother jumps.
    public static class MoodPlay
    {
        // At this trust nothing is drawn over him, so he looks as he did before there was any.
        public const int Plain = 2;
        public const int SteamCount = 4;

        const int Friend = 4;
        const float BlendSeconds = 0.25f;
        const float WaveHeight = 68f;
        const float WaveUnits = 3f;
        const float WaveSpeed = 14f;
        const float JumpUnits = 9f;
        const float JumpsPerSecond = 1.25f;
        const float PuffsPerSecond = 1.3f;
        const float TalkSpeed = 13f;
        const float BangsPerSecond = 3.2f;

        public static bool Shown(int trust) => trust != Plain;

        public static bool Moves(int trust) => trust >= Friend;

        // The feeling without a wave or a jump.
        public static MoodPose Rest(int trust)
        {
            switch (trust)
            {
                case 0: return Crossed(1f, -0.9f, 0.3f, 0f);
                case 1: return Crossed(0.6f, -0.5f, -0.5f, -3f);
                case Plain: return new MoodPose { LeftX = -14.8f, LeftY = 30.6f, RightX = 14.8f, RightY = 30.6f, Arms = true };
                case 3: return Easy(-0.1f, 0.45f);
                case Friend: return Easy(-0.2f, 0.9f);
                default: return Easy(-0.3f, 1f);
            }
        }

        public static MoodPose Of(int trust, float seconds, PrisonViewConfig c)
        {
            MoodPose rest = Rest(trust);
            if (!Moves(trust)) return rest;
            float s = seconds % (trust == Friend ? c.waveEverySeconds : c.cheerEverySeconds);
            if (s >= c.waveSeconds) return rest;
            float near = Math.Min(1f, Math.Min(s, c.waveSeconds - s) / BlendSeconds);
            return MoodPose.Lerp(rest, trust == Friend ? Waving(rest, s) : Cheering(rest, s), near * near * (3f - 2f * near));
        }

        // At the bars of a left cell, toward the corridor; the right row is mirrored.
        public static MoodPose Tells(float s) => new MoodPose
        {
            LeftX = -14.8f, LeftY = 30.6f, RightX = 25f, RightY = 60f, Brow = 0.8f, Smile = -0.3f, Open = 0.15f + 0.35f * Math.Abs((float)Math.Sin(TalkSpeed * s)), LookX = 1f, Lean = 7f, Arms = true,
        };

        public static MoodPose Bangs(float s)
        {
            float hit = Math.Abs((float)Math.Sin(Math.PI * BangsPerSecond * s));
            return new MoodPose
            {
                LeftX = -18f, LeftY = 60f - 6f * hit, RightX = 19f + 7f * hit, RightY = 56f, Brow = 0.3f, Smile = 0.6f, Open = 0.8f, LookX = 1f, Lean = 3f * hit, Arms = true,
            };
        }

        public static MoodPose Mirrored(in MoodPose p) => new MoodPose
        {
            LeftX = -p.RightX, LeftY = p.RightY, RightX = -p.LeftX, RightY = p.LeftY, Brow = p.Brow, Smile = p.Smile, Open = p.Open, LookX = -p.LookX, LookY = p.LookY,
            Tilt = -p.Tilt, Lift = p.Lift, Lean = -p.Lean, Roll = -p.Roll, Shake = -p.Shake, Sit = p.Sit, Arms = p.Arms,
        };

        // An angry man's puff number i: where it is from his feet, its half sizes and how much of it is left.
        public static void Steam(int i, float seconds, out float x, out float y, out float rx, out float ry, out float alpha)
        {
            float u = (PuffsPerSecond * seconds + 0.5f * (i % 2)) % 1f;
            x = (i < SteamCount / 2 ? -1f : 1f) * (13f + 14f * u);
            y = 70f + 10f * u;
            rx = 2f + 3.5f * u;
            ry = 2f + 3f * u;
            alpha = 0.8f * (1f - u);
        }

        static MoodPose Crossed(float brow, float smile, float look, float tilt) => new MoodPose
        {
            LeftX = 7f, LeftY = 44.5f, RightX = -6f, RightY = 41.5f, Brow = brow, Smile = smile, LookX = look, Tilt = tilt, Arms = true,
        };

        static MoodPose Easy(float brow, float smile) => new MoodPose
        {
            LeftX = -14.8f, LeftY = 30.6f, RightX = 17f, RightY = 34f, Brow = brow, Smile = smile, Arms = true,
        };

        static MoodPose Waving(MoodPose p, float s)
        {
            p.RightX = 23f;
            p.RightY = WaveHeight + WaveUnits * (float)Math.Sin(WaveSpeed * s);
            p.Tilt = 3f;
            return p;
        }

        static MoodPose Cheering(MoodPose p, float s)
        {
            p.LeftX = -22f;
            p.RightX = 22f;
            p.LeftY = p.RightY = 73f;
            p.Open = 0.55f;
            p.Lift = JumpUnits * Math.Max(0f, (float)Math.Sin(2.0 * Math.PI * JumpsPerSecond * s));
            return p;
        }
    }
}
