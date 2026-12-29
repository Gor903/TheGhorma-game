using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // The test economy pays 3 for an ad, twice a day, and holds at most 1000.
    public class AdPayTests
    {
        sealed class Days : IDaySource
        {
            public int? Today { get; set; }
        }

        static PlayerSave New(MemoryWardrobeStore store, IDaySource days) => new PlayerSave(store, TestEconomy.Def(), days);

        static ItemDef Item(string id)
        {
            Assert.IsTrue(Catalogue.TryGet(id, out ItemDef item), id);
            return item;
        }

        [Test]
        public void PayAd_IsOneWrite_AndTheRestOfTheSaveStays()
        {
            var store = new MemoryWardrobeStore { Text = "1|owned=cap_red|worn=cap_red|money=cash:5|levels=level01.unseen|jobs=day:3,laundry:1|lent=slick:20" };
            PlayerSave save = New(store, new Days { Today = 4 });
            var earned = new List<(string Source, int Amount)>();
            save.Earned += (source, amount) => earned.Add((source, amount));
            int? seen = null;
            save.Changed += () => seen = save.AdsLeft;
            Assert.AreEqual(2, save.AdsLeft);

            Assert.AreEqual(3, save.PayAd());

            Assert.AreEqual(1, store.Saves);
            Assert.AreEqual(8, save.Money);
            Assert.AreEqual(1, save.AdsLeft);
            Assert.AreEqual(1, seen, "whoever hears of the money already sees the count");
            CollectionAssert.AreEqual(new[] { ("ad", 3) }, earned);
            foreach (string part in new[] { "owned=cap_red", "money=cash:8", "levels=level01.unseen", "jobs=day:3,laundry:1", "ads=day:4,watched:1", "lent=slick:20" })
                StringAssert.Contains(part, store.Text);
            Assert.AreEqual(1, New(store, new Days { Today = 4 }).AdsLeft, "after a restart too");
        }

        [Test]
        public void AtTheLimit_NoneIsLeft_UntilALaterDay()
        {
            var days = new Days { Today = 7 };
            PlayerSave save = New(new MemoryWardrobeStore(), days);

            save.PayAd();
            save.PayAd();

            Assert.AreEqual(0, save.AdsLeft);
            days.Today = 8;
            Assert.AreEqual(2, save.AdsLeft);
            days.Today = 6;
            Assert.AreEqual(0, save.AdsLeft, "an earlier day forgets nothing");
        }

        [Test]
        public void AnUnknownDay_LeavesNull()
        {
            var store = new MemoryWardrobeStore { Text = "1|owned=|worn=|ads=day:3,watched:1" };
            var days = new Days();
            PlayerSave save = New(store, days);

            Assert.IsNull(save.AdsLeft);
            Assert.AreEqual(0, store.Saves);
            days.Today = 3;
            Assert.AreEqual(1, save.AdsLeft);
        }

        [Test]
        public void AFullWallet_StillCountsTheAd()
        {
            var store = new MemoryWardrobeStore { Text = "1|owned=|worn=|money=cash:1000" };
            PlayerSave save = New(store, new Days { Today = 2 });
            int changed = 0;
            save.Changed += () => changed++;

            Assert.AreEqual(0, save.PayAd());

            Assert.AreEqual(1, store.Saves);
            Assert.AreEqual(1, save.AdsLeft);
            Assert.AreEqual(1, changed);
        }

        [Test]
        public void AnAdItem_IsOwnedAndOn_InOneWrite()
        {
            var store = new MemoryWardrobeStore { Text = "1|owned=cap_red|worn=cap_red|money=cash:5" };
            PlayerSave save = New(store, new Days { Today = 1 });

            Assert.IsTrue(save.GiveAdItem(Item("cap_straw")));

            Assert.AreEqual(1, store.Saves);
            Assert.IsTrue(save.Wardrobe.Owns("cap_straw"));
            Assert.AreEqual("cap_straw", save.Wardrobe.Worn.Cap.Id);
            Assert.AreEqual("cap_straw", New(store, new Days { Today = 1 }).Wardrobe.Worn.Cap.Id);
            Assert.AreEqual(5, save.Money);

            Assert.IsFalse(save.GiveAdItem(Item("cap_straw")), "he has it already");
            Assert.AreEqual(1, store.Saves);
        }

        [Test]
        public void ABoughtItem_IsNotGivenByAnAd()
        {
            var store = new MemoryWardrobeStore();
            PlayerSave save = New(store, new Days { Today = 1 });

            foreach (ItemDef item in Catalogue.Items.Where(i => !i.ByAd))
                Assert.IsFalse(save.GiveAdItem(item), item.Id);

            Assert.AreEqual(0, store.Saves);
            Assert.IsFalse(save.Wardrobe.Owns("cap_red"));
        }

        [Test]
        public void AnOldSave_LosesNothing_AndHasNoAdsUntilOnePays()
        {
            const string old = "3|owned=cap_red|worn=cap_red|money=cash:5|jobs=day:3,laundry:1|gift=day:4,next:1|paid=money_small:85944171f73967e8|lent=slick:20";
            var store = new MemoryWardrobeStore { Text = old };
            PlayerSave save = New(store, new Days { Today = 4 });

            save.Write();
            Assert.AreEqual(old, store.Text, "written again as it came");

            save.PayAd();
            Assert.AreEqual(old.Replace("money=cash:5", "money=cash:8").Replace("|lent=", "|ads=day:4,watched:1|lent="), store.Text);
        }
    }
}
