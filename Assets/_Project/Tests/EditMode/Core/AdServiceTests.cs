using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class AdServiceTests
    {
        [Test]
        public void AnAdThatFinishes_RewardsThenClosesOnce()
        {
            var service = new EditorAdService(() => AdAnswer.Finishes);
            string order = "";

            Assert.IsTrue(service.IsReady(AdSpot.Money));
            service.Show(AdSpot.Money, () => order += "R", () => order += "C");

            Assert.AreEqual("RC", order);
        }

        [Test]
        public void AnAdClosedEarly_ClosesWithNoReward()
        {
            var service = new EditorAdService(() => AdAnswer.ClosesEarly);
            string order = "";

            Assert.IsTrue(service.IsReady(AdSpot.Item));
            service.Show(AdSpot.Item, () => order += "R", () => order += "C");

            Assert.AreEqual("C", order);
        }

        [Test]
        public void NoneLoaded_IsNeverReady_AndStillClosesIfShown()
        {
            var service = new EditorAdService(() => AdAnswer.NoneLoaded);
            string order = "";

            Assert.IsFalse(service.IsReady(AdSpot.Money));
            Assert.IsFalse(service.IsReady(AdSpot.Item));
            service.Show(AdSpot.Money, () => order += "R", () => order += "C");

            Assert.AreEqual("C", order);
        }

        [Test]
        public void TheAnswer_IsAskedEachTime_AndTheChangeIsAnnounced()
        {
            AdAnswer answer = AdAnswer.NoneLoaded;
            var service = new EditorAdService(() => answer);
            int heard = 0;
            service.ReadinessChanged += () => heard++;

            Assert.IsFalse(service.IsReady(AdSpot.Money));
            answer = AdAnswer.Finishes;
            service.AnswerChanged();

            Assert.IsTrue(service.IsReady(AdSpot.Money));
            Assert.AreEqual(1, heard);
            Assert.IsTrue(service.Offers);
        }

        [Test]
        public void WithoutAnAnswer_TheEditorAdFinishes()
        {
            string order = "";

            new EditorAdService().Show(AdSpot.Money, () => order += "R", () => order += "C");

            Assert.AreEqual("RC", order);
        }

        [Test]
        public void TheNullService_OffersNothing_AndOnlyCloses()
        {
            var service = new NullAdService();
            string order = "";
            service.ReadinessChanged += () => order += "!";
            service.Init();

            Assert.IsFalse(service.Offers);
            Assert.IsFalse(service.IsReady(AdSpot.Money));
            Assert.IsFalse(service.IsReady(AdSpot.Item));
            service.Show(AdSpot.Money, () => order += "R", () => order += "C");

            Assert.AreEqual("C", order);
        }

        [Test]
        public void WithoutRealAds_ThereIsNoPrivacyChoice()
        {
            foreach (IAdService service in new IAdService[] { new NullAdService(), new EditorAdService() })
            {
                Assert.IsFalse(service.PrivacyRequired);
                Assert.DoesNotThrow(service.ShowPrivacy);
                Assert.DoesNotThrow(() => service.Tick(1f, true));
            }
        }
    }
}
