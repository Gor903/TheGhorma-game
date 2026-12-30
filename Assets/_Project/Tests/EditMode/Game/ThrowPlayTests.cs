using System;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class ThrowPlayTests
    {
        const float Frame = 1f / 60f;
        const float Eps = 1e-3f;
        const float Shove = 1.15f;
        const float Seated = 1.75f;
        const float ArtUnit = 7f;
        const float MostPixels = 25f;
        const float MostUnits = 12f;

        [Test]
        public void HeNeverLeavesTheHallOnceThrown()
        {
            Assert.AreEqual(PeaceLayout.YouX, ThrowPlay.YouX(0f), Eps);
            float last = ThrowPlay.YouX(0f);
            for (float t = 0f; t <= ThrowPlay.End; t += Frame)
            {
                float x = ThrowPlay.YouX(t);
                Assert.GreaterOrEqual(x, last - Eps, "he only flies away, at " + t);
                last = x;
            }
            Assert.AreEqual(PeaceLayout.LandX, ThrowPlay.YouX(ThrowPlay.End), Eps);
        }

        [Test]
        public void TheHandsReachHim_AtTheShove()
        {
            MoodPose him = ThrowPlay.Him(Shove);
            Assert.Less(Math.Abs(ThrowPlay.HimX(Shove) + him.RightX * ArtUnit - ThrowPlay.YouX(Shove)), 100f);
            Assert.AreEqual(1f, him.Open, Eps, "he shouts");
            Assert.Greater(him.Lean, 10f, "with his whole weight");
        }

        [Test]
        public void HeLandsSitting()
        {
            MoodPose you = ThrowPlay.You(Seated);
            Assert.AreEqual(1f, you.Sit, Eps);
            Assert.AreEqual(-25f, you.Lift, Eps);
            Assert.AreEqual(0f, ThrowPlay.You(1f).Sit, Eps);
            Assert.Greater(ThrowPlay.You(1.35f).Lift, 20f, "he flew before");
        }

        [Test]
        public void HeIsFrightened_FromTheGrabOn()
        {
            Assert.IsFalse(ThrowPlay.Scared(0f));
            Assert.IsTrue(ThrowPlay.Scared(0.2f));
            Assert.IsTrue(ThrowPlay.Scared(ThrowPlay.End));
        }

        [Test]
        public void NothingJumps()
        {
            for (float t = Frame; t <= ThrowPlay.End; t += Frame)
            {
                Assert.Less(Math.Abs(ThrowPlay.HimX(t) - ThrowPlay.HimX(t - Frame)), MostPixels, "his step at " + t);
                Assert.Less(Math.Abs(ThrowPlay.YouX(t) - ThrowPlay.YouX(t - Frame)), MostPixels, "the player at " + t);
                AssertNear(ThrowPlay.Him(t - Frame), ThrowPlay.Him(t), "his hands at " + t);
                AssertNear(ThrowPlay.You(t - Frame), ThrowPlay.You(t), "the player's hands at " + t);
            }
        }

        static void AssertNear(in MoodPose a, in MoodPose b, string what)
        {
            Assert.IsTrue(a.Arms && b.Arms, what);
            Assert.Less(Math.Abs(a.LeftX - b.LeftX) + Math.Abs(a.LeftY - b.LeftY), MostUnits, what);
            Assert.Less(Math.Abs(a.RightX - b.RightX) + Math.Abs(a.RightY - b.RightY), MostUnits, what);
        }

        [Test]
        public void TheEnd_IsStill()
        {
            float before = ThrowPlay.End - 0.2f;
            Assert.AreEqual(ThrowPlay.HimX(before), ThrowPlay.HimX(ThrowPlay.End), Eps);
            Assert.AreEqual(ThrowPlay.YouX(before), ThrowPlay.YouX(ThrowPlay.End), Eps);
            MoodPose him = ThrowPlay.Him(ThrowPlay.End), rest = MoodPlay.Rest(0);
            Assert.AreEqual(rest.LeftX, him.LeftX, Eps, "his arms are crossed again");
            Assert.AreEqual(rest.RightY, him.RightY, Eps);
            Assert.AreEqual(0f, ThrowPlay.Streaks(ThrowPlay.End), Eps);
            Assert.AreEqual(0f, ThrowPlay.Dust(ThrowPlay.End), Eps);
        }

        [Test]
        public void TheStars_CircleHisHead_OnlyOnceHeSits()
        {
            for (int i = 0; i < ThrowPlay.StarCount; i++)
            {
                Assert.IsFalse(ThrowPlay.Star(i, 1.3f, out _, out _));
                Assert.IsTrue(ThrowPlay.Star(i, 2.2f, out float x, out float y));
                Assert.Less(Math.Abs(x), 12f);
                Assert.That(y, Is.InRange(40f, 52f));
            }
            ThrowPlay.Star(0, 2.2f, out float first, out _);
            ThrowPlay.Star(1, 2.2f, out float second, out _);
            Assert.Greater(Math.Abs(first - second), 1f, "apart from each other");
        }

        [Test]
        public void SpeedLines_OnlyInTheFlight_AndDust_OnlyAtTheLanding()
        {
            Assert.AreEqual(0f, ThrowPlay.Streaks(1f), Eps);
            Assert.Greater(ThrowPlay.Streaks(1.3f), 0.5f);
            Assert.AreEqual(0f, ThrowPlay.Dust(1.3f), Eps);
            Assert.Greater(ThrowPlay.Dust(1.66f), 0.3f);
        }

        [Test]
        public void TheGift_GoesFromHandToHand_AndSoftensHim()
        {
            Assert.AreEqual(0f, GivePlay.Passed(0.2f), Eps);
            Assert.AreEqual(1f, GivePlay.Passed(0.7f), Eps);
            MoodPose first = GivePlay.Him(0f), last = GivePlay.Him(GivePlay.End);
            Assert.Greater(first.LeftX, 0f, "his arms are crossed at first");
            Assert.Greater(first.Brow, last.Brow);
            Assert.Greater(last.Smile, 0.8f);
            for (float t = Frame; t <= GivePlay.End; t += Frame) AssertNear(GivePlay.Him(t - Frame), GivePlay.Him(t), "his hands at " + t);
            for (float t = Frame; t <= GivePlay.End; t += Frame) AssertNear(GivePlay.You(t - Frame), GivePlay.You(t), "the player's hands at " + t);
        }
    }
}
