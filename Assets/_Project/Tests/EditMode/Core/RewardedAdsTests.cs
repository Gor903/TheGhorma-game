using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class RewardedAdsTests
    {
        const float Frame = 0.02f;

        FakeAdNetwork net;
        RewardedAds ads;
        double now;
        bool online;
        List<Exception> errors;
        string order;

        [SetUp]
        public void Make()
        {
            net = new FakeAdNetwork();
            now = 1000;
            online = true;
            errors = new List<Exception>();
            order = "";
            ads = new RewardedAds(net, () => now, () => online, errors.Add);
        }

        void Tick(bool quiet = false) => ads.Tick(Frame, quiet);

        void Wait(float seconds)
        {
            for (int i = 0; i < seconds; i++)
            {
                now++;
                ads.Tick(1f, false);
            }
        }

        // Consent known from before, started, and an ad in both spots: money first, item second.
        FakeAd[] Ready()
        {
            net.CanRequestAds = true;
            ads.Init();
            net.Updated(true);
            net.Started();
            Tick();
            var loaded = new[] { new FakeAd(), new FakeAd() };
            net.Requests[0].Done(loaded[0]);
            net.Requests[1].Done(loaded[1]);
            Tick();
            Assert.IsTrue(ads.IsReady(AdSpot.Money) && ads.IsReady(AdSpot.Item), "the ads are not ready, so the test would prove nothing");
            return loaded;
        }

        void Show(AdSpot spot = AdSpot.Money) => ads.Show(spot, () => order += "R", () => order += "C");

        [Test]
        public void NothingStarts_UntilConsentAllowsIt()
        {
            ads.Init();
            net.Updated(true);
            Tick();
            Assert.AreEqual(0, net.Starts);
            Assert.AreEqual(0, net.Requests.Count);
        }

        [Test]
        public void EarlierConsent_StartsAtOnce_AndOnlyOnce()
        {
            net.CanRequestAds = true;
            ads.Init();
            Assert.AreEqual(1, net.Starts, "it waited for the update");
            net.Updated(true);
            Tick();
            ads.Init();
            Assert.AreEqual(1, net.Starts);
            Assert.AreEqual(1, net.Updates);
        }

        [Test]
        public void AdsAreAskedFor_OnlyAfterTheStart_OnePerSpot()
        {
            net.CanRequestAds = true;
            ads.Init();
            Tick();
            Assert.AreEqual(0, net.Requests.Count);
            net.Started();
            Tick();
            CollectionAssert.AreEqual(new[] { AdSpot.Money, AdSpot.Item }, net.Requests.Select(r => r.Spot));
        }

        [Test]
        public void TheForm_WaitsForAQuietMoment_AndIsShownOnce()
        {
            net.ConsentRequired = true;
            ads.Init();
            net.Updated(true);
            Tick();
            net.FormLoaded(true);
            Tick();
            Tick();
            Assert.AreEqual(0, net.Forms, "it came while the player was busy");
            Tick(true);
            Tick(true);
            Assert.AreEqual(1, net.Forms);
            net.CanRequestAds = true;
            net.FormDone(true);
            Tick(true);
            Assert.AreEqual(1, net.Starts);
            Assert.AreEqual(1, net.Forms);
        }

        [Test]
        public void AFormThatArrivesWhileThePlayerIsBusy_Waits()
        {
            net.ConsentRequired = true;
            ads.Init();
            net.Updated(true);
            Tick(true);
            Tick(true);
            Assert.AreEqual(1, net.FormLoads);
            Assert.AreEqual(0, net.Forms, "it was opened before it was there");
            net.FormLoaded(true);
            Tick();
            Assert.AreEqual(0, net.Forms, "it opened over a level");
            Tick(true);
            Assert.AreEqual(1, net.Forms);
        }

        [Test]
        public void AFormThatDoesNotLoad_IsAskedForAgain()
        {
            net.ConsentRequired = true;
            ads.Init();
            net.Updated(true);
            Tick();
            net.FormLoaded(false);
            Tick(true);
            Assert.AreEqual(0, net.Forms);
            Wait(AdRetry.FirstDelaySeconds + 1);
            Assert.AreEqual(2, net.Updates);
            net.Updated(true);
            Tick();
            Assert.AreEqual(2, net.FormLoads);
        }

        [Test]
        public void AFormThatFailsOnScreen_IsAskedForAgain()
        {
            net.ConsentRequired = true;
            ads.Init();
            net.Updated(true);
            Tick();
            net.FormLoaded(true);
            Tick(true);
            net.FormDone(false);
            Tick(true);
            Assert.AreEqual(1, net.Forms);
            Wait(AdRetry.FirstDelaySeconds + 1);
            net.Updated(true);
            Tick();
            Assert.AreEqual(2, net.FormLoads);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AnAnswerGivenOnThePrivacyForm_IsNotAskedForAgain(bool formCameFirst)
        {
            net.ConsentRequired = true;
            net.PrivacyRequired = true;
            ads.Init();
            net.Updated(true);
            Tick();
            if (formCameFirst) net.FormLoaded(true);
            Tick();
            ads.ShowPrivacy();
            net.ConsentRequired = false;
            net.CanRequestAds = true;
            net.PrivacyDone();
            if (!formCameFirst) net.FormLoaded(true);
            Tick(true);
            Tick(true);
            Assert.AreEqual(0, net.Forms);
            Assert.AreEqual(1, net.Starts);
        }

        [Test]
        public void NoFormNeeded_NoneShown()
        {
            net.CanRequestAds = true;
            ads.Init();
            net.Updated(true);
            Tick(true);
            Tick(true);
            Assert.AreEqual(0, net.Forms);
        }

        [Test]
        public void AFormThatBreaks_IsReported_AndDoesNotStopEarlierConsent()
        {
            net.ConsentRequired = true;
            net.CanRequestAds = true;
            net.Breaks = new InvalidOperationException();
            ads.Init();
            net.Updated(true);
            net.Started();
            Tick();
            net.FormLoaded(true);
            Tick(true);
            Assert.AreEqual(1, errors.Count);
            net.Requests[0].Done(new FakeAd());
            Tick();
            Assert.IsTrue(ads.IsReady(AdSpot.Money));
        }

        [Test]
        public void AFailedUpdate_IsTriedAgain()
        {
            ads.Init();
            net.Updated(false);
            Tick();
            Wait(AdRetry.FirstDelaySeconds - 1);
            Assert.AreEqual(1, net.Updates);
            Wait(2);
            Assert.AreEqual(2, net.Updates);
        }

        [Test]
        public void AFailedUpdate_IsTriedAtOnceWhenTheInternetReturns()
        {
            online = false;
            ads.Init();
            net.Updated(false);
            Tick();
            Wait(2);
            Assert.AreEqual(1, net.Updates);
            online = true;
            Tick();
            Assert.AreEqual(2, net.Updates);
        }

        [Test]
        public void AFailedLoad_IsTriedAgainLater()
        {
            net.CanRequestAds = true;
            ads.Init();
            net.Started();
            Tick();
            net.Requests[0].Done(null);
            Tick();
            Assert.IsFalse(ads.IsReady(AdSpot.Money));
            Assert.AreEqual(2, net.Requests.Count);
            Wait(AdRetry.FirstDelaySeconds + 1);
            Assert.AreEqual(3, net.Requests.Count);
            Assert.AreEqual(AdSpot.Money, net.Requests[2].Spot);
        }

        [Test]
        public void AnAdThatCannotBeShown_CountsAsAFailedLoad()
        {
            net.CanRequestAds = true;
            ads.Init();
            net.Started();
            Tick();
            var dud = new FakeAd { CanShow = false };
            net.Requests[0].Done(dud);
            for (int i = 0; i < 10; i++) Tick();
            Assert.AreEqual(2, net.Requests.Count, "it was asked for again at once");
            Assert.AreEqual(1, dud.Destroys);
        }

        [Test]
        public void RewardThenClose_PaysOnce_ThenCloses_AndLoadsTheNext()
        {
            FakeAd ad = Ready()[0];
            Show();
            ad.Rewarded();
            ad.Closed();
            Assert.AreEqual("", order, "a callback ran off the main thread");
            Tick();
            Assert.AreEqual("RC", order);
            Assert.AreEqual(1, ad.Destroys);
            Assert.AreEqual(3, net.Requests.Count);
            Assert.AreEqual(AdSpot.Money, net.Requests[2].Spot);
        }

        [Test]
        public void ARewardAfterTheClose_IsPaid_AndTheAdIsKeptForIt()
        {
            FakeAd ad = Ready()[0];
            Show();
            ad.Closed();
            Tick();
            Assert.AreEqual("C", order);
            Assert.AreEqual(0, ad.Destroys, "the ad was thrown away before its reward");
            Wait(5);
            ad.Rewarded();
            Tick();
            Assert.AreEqual("CR", order);
            Assert.AreEqual(1, ad.Destroys);
        }

        [Test]
        public void ARewardAfterTheAdWasLetGo_IsStillPaid()
        {
            FakeAd ad = Ready()[0];
            Show();
            ad.Closed();
            Tick();
            Wait(RewardedAds.LateRewardSeconds + 1);
            Assert.AreEqual(1, ad.Destroys);
            ad.Rewarded();
            Tick();
            Assert.AreEqual("CR", order);
            Assert.AreEqual(1, ad.Destroys);
        }

        [Test]
        public void EveryCallbackTwice_CountsOnce()
        {
            FakeAd ad = Ready()[0];
            Show();
            ad.Rewarded();
            ad.Rewarded();
            ad.Closed();
            ad.Failed();
            ad.Closed();
            ad.Rewarded();
            Tick();
            Assert.AreEqual("RC", order);
        }

        [Test]
        public void ClosedEarly_PaysNothing()
        {
            FakeAd ad = Ready()[0];
            Show();
            ad.Closed();
            Tick();
            Wait(RewardedAds.LateRewardSeconds * 2);
            Assert.AreEqual("C", order);
        }

        [Test]
        public void AnAdThatCannotBeShown_Closes()
        {
            FakeAd ad = Ready()[0];
            Show();
            ad.Failed();
            Tick();
            Assert.AreEqual("C", order);
            Assert.IsTrue(ads.IsReady(AdSpot.Item), "the other spot is stuck");
        }

        [Test]
        public void AnAdThatThrows_Closes_AndIsReported()
        {
            FakeAd ad = Ready()[0];
            ad.Breaks = new InvalidOperationException();
            Show();
            Assert.AreEqual("C", order);
            Assert.AreEqual(1, errors.Count);
        }

        [Test]
        public void NotReady_ClosesAtOnce()
        {
            ads.Init();
            Show();
            Assert.AreEqual("C", order);
        }

        [Test]
        public void ARewardThatThrows_StillCloses()
        {
            FakeAd ad = Ready()[0];
            ads.Show(AdSpot.Money, () => throw new InvalidOperationException(), () => order += "C");
            ad.Rewarded();
            ad.Closed();
            Tick();
            Assert.AreEqual("C", order);
            Assert.AreEqual(1, errors.Count);
        }

        [Test]
        public void ALostClose_ComesInTheEnd_AndALateRewardStillPays()
        {
            FakeAd ad = Ready()[0];
            Show();
            Wait(RewardedAds.LostCloseSeconds - 2);
            Assert.AreEqual("", order);
            Wait(3);
            Assert.AreEqual("C", order);
            ad.Rewarded();
            ad.Closed();
            Tick();
            Assert.AreEqual("CR", order);
        }

        [Test]
        public void WhileOneShows_NoOtherIsReady_AndASecondShowOnlyCloses()
        {
            FakeAd[] loaded = Ready();
            Show();
            Assert.IsFalse(ads.IsReady(AdSpot.Item));
            string second = "";
            ads.Show(AdSpot.Item, () => second += "R", () => second += "C");
            Assert.AreEqual("C", second);
            Assert.AreEqual(0, loaded[1].Shows);
        }

        [Test]
        public void TheSpotAsked_IsTheAdShown()
        {
            FakeAd[] loaded = Ready();
            Show(AdSpot.Item);
            Assert.AreEqual(0, loaded[0].Shows);
            Assert.AreEqual(1, loaded[1].Shows);
        }

        [TestCase(RewardedAds.FreshSeconds)]
        [TestCase(-2.0)]
        public void AnAdTooOldOrOfUnknownAge_IsReplaced(double later)
        {
            FakeAd ad = Ready()[0];
            int heard = 0;
            ads.ReadinessChanged += () => heard++;
            now += later;
            Assert.IsFalse(ads.IsReady(AdSpot.Money));
            Tick();
            Assert.AreEqual(1, ad.Destroys);
            Assert.AreEqual(4, net.Requests.Count);
            Assert.AreEqual(2, heard);
        }

        [Test]
        public void AnAdThatGoesBad_IsReplaced()
        {
            FakeAd ad = Ready()[0];
            ad.CanShow = false;
            Assert.IsFalse(ads.IsReady(AdSpot.Money));
            Tick();
            Assert.AreEqual(1, ad.Destroys);
            Assert.AreEqual(3, net.Requests.Count);
        }

        [Test]
        public void PrivacyChoice_ThrowsAwayAdsOfTheOldChoice()
        {
            FakeAd[] loaded = Ready();
            net.PrivacyRequired = true;
            Assert.IsTrue(ads.PrivacyRequired);
            ads.ShowPrivacy();
            ads.ShowPrivacy();
            Assert.AreEqual(1, net.PrivacyForms);
            Assert.IsFalse(ads.IsReady(AdSpot.Money));
            net.PrivacyDone();
            Tick();
            Assert.AreEqual(1, loaded[0].Destroys);
            Assert.AreEqual(1, loaded[1].Destroys);
            Assert.AreEqual(4, net.Requests.Count);
        }

        [Test]
        public void AnAdAskedForUnderTheOldChoice_IsNotKept()
        {
            net.CanRequestAds = true;
            net.PrivacyRequired = true;
            ads.Init();
            net.Started();
            Tick();
            ads.ShowPrivacy();
            net.PrivacyDone();
            Tick();
            var old = new FakeAd();
            net.Requests[0].Done(old);
            Tick();
            Assert.AreEqual(1, old.Destroys);
            Assert.IsFalse(ads.IsReady(AdSpot.Money));
            Assert.AreEqual(3, net.Requests.Count);
        }

        [Test]
        public void ConsentTakenBack_LoadsNothing()
        {
            Ready();
            net.PrivacyRequired = true;
            ads.ShowPrivacy();
            net.CanRequestAds = false;
            net.PrivacyDone();
            Tick();
            Assert.AreEqual(2, net.Requests.Count);
            Assert.IsFalse(ads.IsReady(AdSpot.Money));
        }

        [Test]
        public void Privacy_IsNotOffered_WhereItIsNotRequired()
        {
            Ready();
            Assert.IsFalse(ads.PrivacyRequired);
            ads.ShowPrivacy();
            Assert.AreEqual(0, net.PrivacyForms);
        }

        [Test]
        public void RewardAndCloseFromOtherThreads_PayOnceAndCloseOnce_OnTheCallersThread()
        {
            int main = Thread.CurrentThread.ManagedThreadId;
            for (int round = 0; round < 200; round++)
            {
                Make();
                FakeAd ad = Ready()[0];
                int paid = 0, closed = 0, foreign = 0;
                ads.Show(AdSpot.Money, () => { paid++; if (Thread.CurrentThread.ManagedThreadId != main) foreign++; },
                    () => { closed++; if (Thread.CurrentThread.ManagedThreadId != main) foreign++; });
                var threads = new[] { new Thread(() => ad.Rewarded()), new Thread(() => ad.Closed()) };
                foreach (Thread t in threads) t.Start();
                foreach (Thread t in threads) t.Join();
                Tick();
                Assert.AreEqual(1, paid);
                Assert.AreEqual(1, closed);
                Assert.AreEqual(0, foreign);
            }
        }
    }
}
