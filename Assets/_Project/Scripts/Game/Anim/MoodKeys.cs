using System;

namespace Hidden.Game
{
    // A feeling that changes along a clock: poses at their moments, eased from one to the next.
    public sealed class MoodKeys
    {
        readonly float[] times;
        readonly MoodPose[] poses;

        public MoodKeys(params (float Time, MoodPose Pose)[] keys)
        {
            times = Array.ConvertAll(keys, k => k.Time);
            poses = Array.ConvertAll(keys, k => k.Pose);
        }

        public MoodPose At(float t)
        {
            for (int i = 1; i < times.Length; i++)
                if (t < times[i]) return MoodPose.Lerp(poses[i - 1], poses[i], Between(t, times[i - 1], times[i]));
            return poses[poses.Length - 1];
        }

        // Eased from 0 at the first moment to 1 at the second.
        public static float Between(float t, float from, float to)
        {
            float u = Math.Min(1f, Math.Max(0f, (t - from) / (to - from)));
            return u * u * (3f - 2f * u);
        }
    }
}
