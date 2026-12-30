using System;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class MoodPlayTests
    {
        const float Frame = 1f / 60f;
        const float Eps = 1e-2f;
        const int Friend = 4;
        const int Brother = 5;
        static readonly int[] Moods = { 0, 1, 3, Friend, Brother };
        static readonly PrisonViewConfig Look = new PrisonViewConfig();

        static MoodPose Of(int trust, float seconds) => MoodPlay.Of(trust, seconds, Look);

        static void AssertSame(in MoodPose a, in MoodPose b, float eps, string what)
        {
            object x = a, y = b;
            foreach (var field in typeof(MoodPose).GetFields())
            {
                if (field.FieldType == typeof(float)) Assert.AreEqual((float)field.GetValue(x), (float)field.GetValue(y), eps, what + " " + field.Name);
                else Assert.AreEqual(field.GetValue(x), field.GetValue(y), what + " " + field.Name);
            }
        }

        [Test]
        public void EachTrust_HasItsOwnFace()
        {
            for (int i = 1; i < Moods.Length; i++) Assert.Greater(MoodPlay.Rest(Moods[i]).Smile, MoodPlay.Rest(Moods[i - 1]).Smile, "trust " + Moods[i]);
            Assert.Greater(MoodPlay.Rest(0).Brow, MoodPlay.Rest(1).Brow);
            Assert.Greater(MoodPlay.Rest(1).Brow, 0f);
            foreach (int trust in Moods) Assert.IsTrue(MoodPlay.Rest(trust).Arms, "trust " + trust);
        }

        [Test]
        public void AngryAndWary_CrossTheirArms()
        {
            for (int trust = 0; trust < MoodPlay.Plain; trust++)
            {
                MoodPose pose = Of(trust, 0f);
                Assert.Greater(pose.LeftX, 0f, "trust " + trust);
                Assert.Less(pose.RightX, 0f, "trust " + trust);
            }
        }

        [Test]
        public void OnlyTwoIsPlain()
        {
            Assert.IsFalse(MoodPlay.Shown(MoodPlay.Plain));
            foreach (int trust in Moods) Assert.IsTrue(MoodPlay.Shown(trust), "trust " + trust);
        }

        [Test]
        public void TheWave_ComesAndGoes()
        {
            Assert.Greater(Of(Friend, Look.waveSeconds / 2f).RightY, 60f);
            Assert.AreEqual(34f, Of(Friend, 3f).RightY, Eps);
            AssertSame(MoodPlay.Rest(Friend), Of(Friend, 3f), Eps, "between two waves");
        }

        [Test]
        public void TheHappyOne_Jumps_AndNeverSinks()
        {
            float highest = 0f;
            for (float t = 0f; t < Look.cheerEverySeconds; t += Frame)
            {
                float lift = Of(Brother, t).Lift;
                Assert.GreaterOrEqual(lift, 0f, "at " + t);
                highest = Math.Max(highest, lift);
            }
            Assert.Greater(highest, 8f);
            MoodPose rest = MoodPlay.Rest(Brother);
            Assert.AreEqual(0f, rest.Lift);
            Assert.AreEqual(0f, rest.Tilt);
        }

        [Test]
        public void OnlyTheFriendly_Move()
        {
            for (int trust = 0; trust <= Brother; trust++) Assert.AreEqual(trust >= Friend, MoodPlay.Moves(trust), "trust " + trust);
        }

        [Test]
        public void EveryLoop_Closes()
        {
            AssertSame(Of(Friend, 0f), Of(Friend, Look.waveEverySeconds - 0.001f), Eps, "the wave");
            AssertSame(Of(Brother, 0f), Of(Brother, Look.cheerEverySeconds - 0.001f), Eps, "the cheer");
            AssertSame(Of(Friend, Look.waveSeconds - 0.001f), Of(Friend, Look.waveSeconds), Eps, "the arm is down when the wave ends");
            AssertSame(Of(Brother, Look.waveSeconds - 0.001f), Of(Brother, Look.waveSeconds), Eps, "the arms are down when the cheer ends");
        }

        [Test]
        public void TheSnitch_LeansToTheBars_AndTalks()
        {
            float widest = 0f, narrowest = 1f;
            for (float t = 0f; t < 1f; t += Frame)
            {
                MoodPose pose = MoodPlay.Tells(t);
                Assert.Greater(pose.Lean, 0f);
                Assert.AreEqual(1f, pose.LookX);
                Assert.IsTrue(pose.Arms);
                widest = Math.Max(widest, pose.Open);
                narrowest = Math.Min(narrowest, pose.Open);
            }
            Assert.Greater(widest - narrowest, 0.2f, "his mouth moves");
        }

        [Test]
        public void TheFriend_BangsWithBothHands()
        {
            float near = 100f, far = 0f, low = 100f, high = 0f;
            for (float t = 0f; t < 1f; t += Frame)
            {
                MoodPose pose = MoodPlay.Bangs(t);
                near = Math.Min(near, pose.RightX);
                far = Math.Max(far, pose.RightX);
                low = Math.Min(low, pose.LeftY);
                high = Math.Max(high, pose.LeftY);
                Assert.IsTrue(pose.Arms);
            }
            Assert.AreEqual(19f, near, 0.2f);
            Assert.AreEqual(26f, far, 0.2f);
            Assert.AreEqual(54f, low, 0.2f);
            Assert.AreEqual(60f, high, 0.2f);
        }

        [Test]
        public void Mirrored_SwapsTheHands_AndTurnsTheRest()
        {
            var pose = new MoodPose
            {
                LeftX = 1f, LeftY = 2f, RightX = 3f, RightY = 4f, Brow = 5f, Smile = 6f, Open = 7f, LookX = 8f, LookY = 9f, Tilt = 10f, Lift = 11f, Lean = 12f, Roll = 13f, Shake = 14f, Sit = 15f, Arms = true,
            };
            var other = new MoodPose
            {
                LeftX = -3f, LeftY = 4f, RightX = -1f, RightY = 2f, Brow = 5f, Smile = 6f, Open = 7f, LookX = -8f, LookY = 9f, Tilt = -10f, Lift = 11f, Lean = -12f, Roll = -13f, Shake = -14f, Sit = 15f, Arms = true,
            };
            AssertSame(other, MoodPlay.Mirrored(pose), Eps, "mirrored");
            AssertSame(pose, MoodPlay.Mirrored(MoodPlay.Mirrored(pose)), Eps, "and back");
        }

        [Test]
        public void Steam_LeavesBothEars_AndFades()
        {
            for (int i = 0; i < MoodPlay.SteamCount; i++)
            {
                MoodPlay.Steam(i, 0.1f, out float x, out float y, out float rx, out float ry, out float alpha);
                MoodPlay.Steam(i, 0.2f, out float laterX, out float laterY, out float laterRx, out _, out float laterAlpha);
                Assert.AreEqual(i < 2 ? -1 : 1, Math.Sign(x), "puff " + i);
                Assert.Greater(Math.Abs(laterX), Math.Abs(x));
                Assert.Greater(laterY, y);
                Assert.Greater(laterRx, rx);
                Assert.Greater(ry, 0f);
                Assert.Less(laterAlpha, alpha);
            }
        }
    }
}
