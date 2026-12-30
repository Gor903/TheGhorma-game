using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // The test economy pays 3 for an ad, twice a day, and holds at most 1000.
    public class ShopModelAdTests
    {
        sealed class Days : IDaySource
        {
            public int? Today { get; set; } = 5;
        }

        MemoryWardrobeStore store;
        HandAds ads;
        Days days;
        PlayerSave save;
        ShopModel shop;
        string said;

        [SetUp]
        public void SetUp() => Make(null);

        void Make(string text, IAdService service = null)
        {
            store = new MemoryWardrobeStore { Text = text };
            ads = new HandAds();
            days = new Days();
            save = new PlayerSave(store, TestEconomy.Def(), days);
            shop = new ShopModel(save, new EditorPurchaseService(), null, service ?? ads);
            said = null;
            shop.Said += text2 => said = text2;
        }

        static ShopTab Caps => ShopTab.All.First(t => t.Slot == ItemSlot.Cap);

        [Test]
        public void TheMoneyAd_Offers_ThenIsWatched_PaidOnce_AndToldWhenClosed()
        {
            shop.Open(ShopTab.Money);
            Assert.IsTrue(shop.AdChosen);
            Assert.IsNull(shop.Pack);
            Assert.AreEqual(ShopButton.Watch, shop.Button);
            Assert.AreEqual(Strings.Key.PaidWhenAdEnds, shop.Note);
            int saves = store.Saves;

            shop.Press();
            shop.Press();

            Assert.AreEqual(1, ads.Shows, "a double tap shows one ad");
            Assert.AreEqual(ShopButton.NoAd, shop.Button);

            ads.Rewarded();
            ads.Rewarded();

            Assert.AreEqual(3, shop.Money);
            Assert.AreEqual(saves + 1, store.Saves);
            Assert.IsNull(said);
            StringAssert.Contains("ads=day:5,watched:1", store.Text);

            ads.Closed();
            ads.Closed();
            ads.Rewarded();

            Assert.AreEqual("You got 3!", said);
            Assert.AreEqual(3, shop.Money);
            Assert.AreEqual(ShopButton.Watch, shop.Button);
            Assert.AreEqual(1, shop.AdsLeft);
            Assert.AreEqual(3, shop.AdPay);
            Assert.AreEqual(2, shop.AdsPerDay);
        }

        [Test]
        public void ClosedEarly_GivesNothing()
        {
            shop.Open(ShopTab.Money);
            shop.Press();

            ads.Closed();

            Assert.AreEqual(0, shop.Money);
            Assert.IsNull(said);
            Assert.AreEqual(2, shop.AdsLeft);
        }

        [Test]
        public void AShutShop_StillPays_AndTheWordsAreThereAtTheNextOpening()
        {
            shop.Open(ShopTab.Money);
            shop.Press();
            ads.Closed();
            shop.Close();

            ads.Rewarded();

            Assert.AreEqual(3, shop.Money);
            Assert.AreEqual("You got 3!", shop.Message);
            shop.Open(ShopTab.Money);
            Assert.AreEqual("You got 3!", shop.Message);
        }

        [Test]
        public void WhenNoneIsLeftToday_TheButtonSaysTomorrow_UntilALaterDay()
        {
            shop.Open(ShopTab.Money);
            for (int i = 0; i < 2; i++)
            {
                shop.Press();
                ads.Rewarded();
                ads.Closed();
            }

            Assert.AreEqual(ShopButton.Tomorrow, shop.Button);
            Assert.AreEqual(Strings.Key.PaidWhenAdEnds, shop.Note);
            Assert.AreEqual(0, shop.AdsLeft);

            days.Today = 6;
            Assert.AreEqual(ShopButton.Watch, shop.Button);
        }

        [Test]
        public void AnUnknownDay_IsGrey_UsesNothingUp_AndWakesWhenKnown()
        {
            days.Today = null;
            shop.Open(ShopTab.Money);

            Assert.AreEqual(ShopButton.NoAd, shop.Button);
            Assert.AreEqual(Strings.Key.AdsConnect, shop.Note);
            Assert.IsNull(shop.AdsLeft);
            shop.Press();
            Assert.AreEqual(0, ads.Shows);

            days.Today = 5;
            Assert.AreEqual(ShopButton.Watch, shop.Button);
            Assert.AreEqual(Strings.Key.PaidWhenAdEnds, shop.Note);
        }

        [Test]
        public void AFullWallet_HidesTheMoneyAd()
        {
            Make("1|owned=|worn=|money=cash:999");
            shop.Open(ShopTab.Money);

            Assert.AreEqual(ShopButton.Hidden, shop.Button);
            Assert.AreEqual(Strings.Key.MoneyFull, shop.Note);
        }

        [Test]
        public void NoneLoaded_OrOneUp_IsGrey()
        {
            shop.Open(ShopTab.Money);
            ads.Ready = false;
            Assert.AreEqual(ShopButton.NoAd, shop.Button);
            Assert.AreEqual(Strings.Key.PaidWhenAdEnds, shop.Note);
            shop.Tap("cap_straw");
            Assert.AreEqual(ShopButton.NoAd, shop.Button);
            Assert.AreEqual(Strings.Key.YoursToKeep, shop.Note);

            ads.Ready = true;
            Assert.AreEqual(ShopButton.Watch, shop.Button);
            shop.Press();
            Assert.AreEqual(ShopButton.NoAd, shop.Button, "one is up");
            shop.TapAd();
            Assert.AreEqual(ShopButton.NoAd, shop.Button, "one is up");
        }

        [Test]
        public void AnAdItem_IsWatchedForThenWornAndOwned_AndToldWhenClosed()
        {
            shop.Tap("cap_straw");
            Assert.AreEqual(ShopButton.Watch, shop.Button);
            Assert.AreEqual(Strings.Key.YoursToKeep, shop.Note);
            int worn = 0;
            shop.WornChanged += () => worn++;

            shop.Press();
            shop.Close();
            ads.Rewarded();

            Assert.IsTrue(shop.Worn.Wears("cap_straw"));
            Assert.IsTrue(shop.Owns("cap_straw"));
            Assert.AreEqual(1, worn);
            Assert.IsNull(said);

            ads.Closed();

            Assert.AreEqual("Straw hat is yours!", shop.Message);
            Assert.AreEqual(ShopButton.TakeOff, shop.Button);
        }

        [Test]
        public void AnAdItemOnShow_IsOnThePreviewAndSelected()
        {
            shop.Open(Caps);
            shop.Tap("cap_paper");
            shop.Press();

            ads.Rewarded();
            ads.Closed();

            Assert.IsTrue(shop.Shown.Wears("cap_paper"));
            Assert.AreEqual("cap_paper", shop.Selected.Id);
            Assert.AreEqual(ShopButton.TakeOff, shop.Button);
            Assert.AreEqual(Strings.Key.YouOwnThis, shop.Note);
        }

        [Test]
        public void AnOwnedAdItem_IsUsedAndTakenOffLikeAnyOther()
        {
            Make("1|owned=extra_scarf|worn=");
            shop.Tap("extra_scarf");

            Assert.AreEqual(ShopButton.Use, shop.Button);
            shop.Press();
            Assert.AreEqual(ShopButton.TakeOff, shop.Button);
            shop.Press();
            Assert.IsFalse(shop.Worn.Wears("extra_scarf"));
            Assert.AreEqual(0, ads.Shows);
        }

        [Test]
        public void WithoutAds_AdItemsAreHidden_ButAnOwnedOneIsShown()
        {
            Make("1|owned=cap_straw|worn=", new NullAdService());

            CollectionAssert.AreEqual(new[] { "cap_none", "cap_red", "cap_black", "cap_beanie", "cap_bucket", "cap_gold", "cap_straw" }, shop.Items(Caps).Select(i => i.Id));
            Assert.IsFalse(shop.AdOffered);
            shop.Tap("cap_paper");
            Assert.AreNotEqual("cap_paper", shop.Selected?.Id, "a hidden item cannot be tried on");
            shop.Tap("cap_straw");
            Assert.AreEqual(ShopButton.Use, shop.Button);
        }

        [Test]
        public void WithAds_EveryItemOfASlotIsShown()
        {
            Assert.AreEqual(9, shop.Items(Caps).Count());
            Assert.IsEmpty(shop.Items(ShopTab.Money));
            Assert.IsTrue(shop.AdOffered);
        }

        [Test]
        public void TheMoneyTab_OpensOnTheAd_AlsoByTheTabButton_ButNotWithoutAds()
        {
            shop.Open(ShopTab.Money);
            Assert.IsTrue(shop.AdChosen);
            shop.SelectTab(ItemSlot.Cap);
            Assert.IsFalse(shop.AdChosen);
            shop.SelectTab(ShopTab.Money);
            Assert.IsTrue(shop.AdChosen);

            Make(null, new NullAdService());
            shop.Open(ShopTab.Money);
            Assert.IsFalse(shop.AdChosen);
            Assert.IsNotNull(shop.Pack);
            shop.TapAd();
            Assert.IsFalse(shop.AdChosen, "no ad card without ads");
        }

        [Test]
        public void ATappedPack_LeavesTheAd_AndTheAdCanBeTappedBack()
        {
            shop.Open(ShopTab.Money);

            shop.TapPack("money_large");
            Assert.IsFalse(shop.AdChosen);
            Assert.AreEqual("money_large", shop.Pack.id);

            shop.TapAd();
            Assert.IsTrue(shop.AdChosen);
            Assert.IsNull(shop.Pack);
            Assert.IsNull(shop.Selected);
            Assert.AreEqual(ShopButton.Watch, shop.Button);
        }

        [Test]
        public void TheAdItems_AreNotInTheStore_SoNothingBuysOrRestoresThem()
        {
            Assert.AreEqual("", shop.Price("cap_straw"));
            Assert.AreNotEqual("", shop.Price("cap_red"));
            Assert.AreEqual(19, Catalogue.Products.Count);
        }

        [Test]
        public void TheEditorAd_FollowsItsAnswerLive()
        {
            AdAnswer answer = AdAnswer.NoneLoaded;
            var editor = new EditorAdService(() => answer);
            Make(null, editor);
            int changed = 0;
            shop.Changed += () => changed++;
            shop.Tap("extra_scarf");
            changed = 0;
            Assert.AreEqual(ShopButton.NoAd, shop.Button);

            answer = AdAnswer.ClosesEarly;
            editor.AnswerChanged();
            Assert.AreEqual(1, changed);
            Assert.AreEqual(ShopButton.Watch, shop.Button);
            shop.Press();
            Assert.IsFalse(shop.Owns("extra_scarf"));
            Assert.AreEqual(ShopButton.Watch, shop.Button);

            answer = AdAnswer.Finishes;
            shop.Press();
            Assert.IsTrue(shop.Owns("extra_scarf"));
            Assert.AreEqual(ShopButton.TakeOff, shop.Button);
            Assert.AreEqual("Red scarf is yours!", said);
        }

        [Test]
        public void ThePrivacyLine_IsOnlyOnTheMoneyTab_AndOnlyWhereRequired()
        {
            shop.Open(ShopTab.Money);
            Assert.IsFalse(shop.PrivacyShown);
            shop.OpenPrivacy();
            Assert.AreEqual(0, ads.PrivacyShows);

            ads.Privacy = true;
            Assert.IsTrue(shop.PrivacyShown);
            shop.OpenPrivacy();
            Assert.AreEqual(1, ads.PrivacyShows);

            shop.SelectTab(Caps);
            Assert.IsFalse(shop.PrivacyShown);
        }
    }
}
