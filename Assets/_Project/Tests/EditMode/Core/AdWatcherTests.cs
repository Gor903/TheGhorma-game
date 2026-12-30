using System.Collections.Generic;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // The test economy pays 3 for an ad and allows 2 a day.
    public class AdWatcherTests
    {
        sealed class Days : IDaySource
        {
            public int? Today { get; set; } = 5;
        }

        MemoryWardrobeStore store;
        HandAds ads;
        Days days;
        PlayerSave save;
        AdWatcher watcher;
        List<ItemDef> given;
        List<(ItemDef Item, int Money)> told;
        ItemDef straw;

        [SetUp]
        public void SetUp()
        {
            store = new MemoryWardrobeStore();
            days = new Days();
            Make();
            Assert.IsTrue(Catalogue.TryGet("cap_straw", out straw));
        }

        void Make()
        {
            ads = new HandAds();
            save = new PlayerSave(store, TestEconomy.Def(), days);
            watcher = new AdWatcher(save, ads);
            given = new List<ItemDef>();
            told = new List<(ItemDef Item, int Money)>();
            watcher.ItemGiven += given.Add;
            watcher.Finished += (item, money) => told.Add((item, money));
        }

        [Test]
        public void Start_MarksItBusyBeforeShow_AndRefusesASecondAd()
        {
            bool busyInside = false;
            ads.OnShow = () => busyInside = watcher.Busy;

            Assert.IsTrue(watcher.Start(null));
            Assert.IsTrue(busyInside, "a fake ad may answer inside Show");
            Assert.IsFalse(watcher.IsReady(AdSpot.Money));
            Assert.IsFalse(watcher.Start(null), "a double tap");
            Assert.IsFalse(watcher.Start(straw));

            Assert.AreEqual(1, ads.Shows);
            CollectionAssert.AreEqual(new[] { AdSpot.Money }, ads.Spots);
        }

        [Test]
        public void AnItemAd_AsksForTheItemSpot()
        {
            watcher.Start(straw);

            CollectionAssert.AreEqual(new[] { AdSpot.Item }, ads.Spots);
        }

        [Test]
        public void NoneLoaded_NothingStarts()
        {
            ads.Ready = false;

            Assert.IsFalse(watcher.IsReady(AdSpot.Money));
            Assert.IsFalse(watcher.Start(null));
            Assert.IsFalse(watcher.Busy);
            Assert.AreEqual(0, ads.Shows);
        }

        [Test]
        public void ClosedWithoutAReward_GivesCountsAndSaysNothing()
        {
            watcher.Start(null);

            ads.Closed();

            Assert.IsFalse(watcher.Busy);
            Assert.AreEqual(0, save.Money);
            Assert.AreEqual(2, save.AdsLeft);
            Assert.AreEqual(0, store.Saves);
            CollectionAssert.IsEmpty(told);
        }

        [Test]
        public void ARewardBeforeTheClose_IsSavedAtOnce_AndToldWhenClosed()
        {
            watcher.Start(null);

            ads.Rewarded();

            Assert.AreEqual(3, save.Money);
            Assert.AreEqual(1, store.Saves);
            Assert.IsTrue(watcher.Busy);
            CollectionAssert.IsEmpty(told);

            ads.Closed();

            Assert.IsFalse(watcher.Busy);
            CollectionAssert.AreEqual(new[] { ((ItemDef)null, 3) }, told);
        }

        [Test]
        public void ARewardAfterTheClose_StillPaysOnce_AndIsToldAtOnce()
        {
            watcher.Start(null);
            ads.Closed();
            CollectionAssert.IsEmpty(told);

            ads.Rewarded();

            Assert.AreEqual(3, save.Money);
            Assert.AreEqual(1, store.Saves);
            CollectionAssert.AreEqual(new[] { ((ItemDef)null, 3) }, told);
        }

        [Test]
        public void TheSameCallbackTwice_IsIgnored()
        {
            watcher.Start(null);

            ads.Rewarded();
            ads.Rewarded();
            ads.Closed();
            ads.Closed();
            ads.Rewarded();

            Assert.AreEqual(3, save.Money);
            Assert.AreEqual(1, store.Saves);
            Assert.AreEqual(1, told.Count);
            Assert.AreEqual(1, save.AdsLeft);
        }

        [Test]
        public void AnOldAdsCallbacks_DoNothingToTheNextAd()
        {
            watcher.Start(null);
            System.Action oldReward = ads.Rewarded, oldClose = ads.Closed;
            oldReward();
            oldClose();
            Assert.IsTrue(watcher.Start(null));

            oldReward();
            oldClose();

            Assert.AreEqual(3, save.Money);
            Assert.IsTrue(watcher.Busy, "the new ad is still up");
            Assert.AreEqual(1, told.Count);
        }

        [Test]
        public void AnItemAd_IsSavedOwnedAndWorn_ThenToldWhenClosed()
        {
            watcher.Start(straw);

            ads.Rewarded();

            CollectionAssert.AreEqual(new[] { straw }, given);
            Assert.IsTrue(save.Wardrobe.Owns("cap_straw"));
            Assert.AreEqual("cap_straw", save.Wardrobe.Worn.Cap.Id);
            Assert.AreEqual(1, store.Saves);
            CollectionAssert.IsEmpty(told);

            ads.Closed();

            CollectionAssert.AreEqual(new[] { (straw, 0) }, told);
            Assert.AreEqual(2, save.AdsLeft, "an item ad uses no money ad up");
        }

        [Test]
        public void AnItemAlreadyOwned_ChangesAndSaysNothing()
        {
            save.GiveAdItem(straw);
            int saves = store.Saves;
            watcher.Start(straw);

            ads.Rewarded();
            ads.Closed();

            Assert.AreEqual(saves, store.Saves);
            CollectionAssert.IsEmpty(given);
            CollectionAssert.IsEmpty(told);
            Assert.IsFalse(watcher.Busy);
        }

        [Test]
        public void MidnightDuringTheAd_CountsForTheDayTheRewardArrives()
        {
            watcher.Start(null);
            days.Today = 6;

            ads.Rewarded();
            ads.Closed();

            Assert.AreEqual(1, save.AdsLeft);
            StringAssert.Contains("ads=day:6,watched:1", store.Text);
        }

        [Test]
        public void APurchaseDuringTheAd_AndTheRewardBothLand()
        {
            watcher.Start(null);
            save.Earn("pack", 10);

            ads.Rewarded();
            ads.Closed();

            Assert.AreEqual(13, save.Money);
            StringAssert.Contains("money=cash:13", store.Text);
            StringAssert.Contains("ads=day:5,watched:1", store.Text);
        }

        [Test]
        public void TheReward_IsSavedBeforeTheWords()
        {
            int moneyWhenTold = -1;
            watcher.Finished += (item, money) => moneyWhenTold = new PlayerSave(store, TestEconomy.Def(), days).Money;
            bool ownedWhenGiven = false, ownedWhenTold = false;
            watcher.ItemGiven += item => ownedWhenGiven = new PlayerSave(store, TestEconomy.Def(), days).Wardrobe.Owns(item.Id);

            watcher.Start(null);
            ads.Rewarded();
            ads.Closed();
            Assert.AreEqual(3, moneyWhenTold);

            watcher.Finished += (item, money) => ownedWhenTold = item != null && new PlayerSave(store, TestEconomy.Def(), days).Wardrobe.Worn.Wears(item.Id);
            watcher.Start(straw);
            ads.Closed();
            ads.Rewarded();

            Assert.IsTrue(ownedWhenGiven);
            Assert.IsTrue(ownedWhenTold);
        }

        [Test]
        public void Changed_ComesWhenAnAdStartsEndsOrBecomesReady()
        {
            int changed = 0;
            watcher.Changed += () => changed++;

            watcher.Start(null);
            Assert.AreEqual(1, changed);
            ads.Closed();
            Assert.AreEqual(2, changed);
            ads.Raise();
            Assert.AreEqual(3, changed);
        }

        [Test]
        public void AnAdThatBreaksAsItStarts_IsOver_AndTheNextOneCanStart()
        {
            ads.OnShow = () => throw new System.InvalidOperationException("no ad");
            Assert.Throws<System.InvalidOperationException>(() => watcher.Start(null));

            Assert.IsFalse(watcher.Busy);
            Assert.AreEqual(0, save.Money);
            ads.OnShow = null;
            Assert.IsTrue(watcher.Start(null));
        }
    }
}
