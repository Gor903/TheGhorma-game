using System;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class CatalogueTests
    {
        // The paid rows of the publishing sheet, which the store listing is made from.
        static readonly (string Id, string Price)[] Paid =
        {
            ("skin_tone_2", "$1.99"), ("skin_tone_3", "$1.99"), ("skin_tone_4", "$1.99"), ("skin_tone_5", "$1.99"),
            ("outfit_stripes", "$1.99"), ("outfit_guard", "$2.99"), ("outfit_ninja", "$3.99"), ("outfit_gold", "$4.99"),
            ("cap_red", "$0.99"), ("cap_black", "$0.99"), ("cap_beanie", "$0.99"), ("cap_bucket", "$0.99"), ("cap_gold", "$1.99"),
            ("extra_gold_chain", "$1.99"), ("extra_gold_bracelet", "$0.99"), ("extra_prayer_beads", "$0.99"),
            ("extra_gold_earring", "$0.99"), ("extra_sunglasses", "$0.99"), ("extra_the_ghorma", "$7.77"),
        };

        [Test]
        public void Ids_AreUnique()
        {
            CollectionAssert.AllItemsAreUnique(Catalogue.Items.Select(i => i.Id));
        }

        [Test]
        public void PaidItems_MatchThePublishingSheet()
        {
            var paid = Catalogue.Items.Where(i => i.ProductId != null).Select(i => (i.Id, i.EditorPrice)).ToArray();

            CollectionAssert.AreEquivalent(Paid, paid);
            CollectionAssert.AreEquivalent(Paid, Catalogue.Products.Select(p => (p.Id, p.EditorPrice)));
        }

        [Test]
        public void EveryItem_IsAOneTimeProduct()
        {
            Assert.AreEqual(Paid.Length, Catalogue.Products.Count);
            Assert.IsTrue(Catalogue.Products.All(p => p.Kind == ProductKind.OneTime));
        }

        [Test]
        public void ProductId_IsTheItemId_OnlyWhenPaid()
        {
            foreach (ItemDef item in Catalogue.Items)
                Assert.AreEqual(item.EditorPrice == null ? null : item.Id, item.ProductId, item.Id);
        }

        [Test]
        public void EachSlot_HasOneFreeDefault_ExceptExtras()
        {
            foreach (ItemSlot slot in new[] { ItemSlot.Skin, ItemSlot.Outfit, ItemSlot.Cap })
            {
                Assert.AreEqual(1, Catalogue.InSlot(slot).Count(i => i.Free), slot.ToString());
                Assert.IsTrue(Catalogue.Default(slot).Free, slot.ToString());
            }
            Assert.AreEqual("skin_tone_1", Catalogue.Default(ItemSlot.Skin).Id);
            Assert.AreEqual("outfit_classic", Catalogue.Default(ItemSlot.Outfit).Id);
            Assert.AreEqual("cap_none", Catalogue.Default(ItemSlot.Cap).Id);
            Assert.IsNull(Catalogue.Default(ItemSlot.Extra));
            Assert.IsFalse(Catalogue.InSlot(ItemSlot.Extra).Any(i => i.Free));
        }

        [Test]
        public void AllPaidTones_ShareOnePrice()
        {
            var prices = Catalogue.InSlot(ItemSlot.Skin).Where(i => !i.Free).Select(i => i.EditorPrice).Distinct().ToArray();

            Assert.AreEqual(1, prices.Length);
            Assert.AreEqual(4, Catalogue.InSlot(ItemSlot.Skin).Count(i => !i.Free));
        }

        [Test]
        public void SlotSizes_MatchTheShopTabs()
        {
            Assert.AreEqual(5, Catalogue.InSlot(ItemSlot.Skin).Count());
            Assert.AreEqual(7, Catalogue.InSlot(ItemSlot.Outfit).Count());
            Assert.AreEqual(9, Catalogue.InSlot(ItemSlot.Cap).Count());
            Assert.AreEqual(9, Catalogue.InSlot(ItemSlot.Extra).Count());
            Assert.IsEmpty(Catalogue.InSlot(null));
        }

        [Test]
        public void AnItem_IsBoughtOrGotWithAnAd_NeverBoth()
        {
            foreach (ItemDef item in Catalogue.Items)
            {
                Assert.IsFalse(item.ByAd && item.EditorPrice != null, item.Id);
                Assert.Throws<ArgumentException>(() => new ItemDef(item.Id, item.Slot, item.NameKey, "$0.99", byAd: true), item.Id);
            }
        }

        [Test]
        public void NoSkinColour_IsGotWithAnAd()
        {
            foreach (ItemDef item in Catalogue.InSlot(ItemSlot.Skin))
            {
                Assert.IsFalse(item.ByAd, item.Id);
                Assert.Throws<ArgumentException>(() => new ItemDef(item.Id, ItemSlot.Skin, item.NameKey, null, byAd: true), item.Id);
            }
        }

        [Test]
        public void AdItems_ComeLastInTheirSlot()
        {
            foreach (ItemSlot slot in new[] { ItemSlot.Outfit, ItemSlot.Cap, ItemSlot.Extra })
            {
                bool[] byAd = Catalogue.InSlot(slot).Select(i => i.ByAd).ToArray();
                Assert.IsTrue(byAd.Any(b => b), slot.ToString());
                Assert.AreEqual(byAd.OrderBy(b => b).ToArray(), byAd, slot.ToString());
            }
        }

        [Test]
        public void AdItems_AreNoStoreProducts()
        {
            string[] ads = { "outfit_cook", "outfit_green", "cap_paper", "cap_headband", "cap_straw", "extra_scarf", "extra_plaster", "extra_watch" };
            CollectionAssert.AreEquivalent(ads, Catalogue.Items.Where(i => i.ByAd).Select(i => i.Id));
            foreach (string id in ads)
            {
                Assert.IsTrue(Catalogue.TryGet(id, out ItemDef item), id);
                Assert.IsFalse(item.Free, id);
                Assert.IsNull(item.ProductId, id);
                CollectionAssert.DoesNotContain(Catalogue.Products.Select(p => p.Id), id);
            }
        }

        [Test]
        public void EveryNameKey_HasText()
        {
            foreach (ItemDef item in Catalogue.Items)
                Assert.IsTrue(Strings.TryGet(item.NameKey, out string text) && text.Length > 0, item.Id);
        }

        [Test]
        public void OnlyThePluralNames_AreMarkedPlural()
        {
            CollectionAssert.AreEquivalent(new[] { "outfit_stripes", "extra_prayer_beads", "extra_sunglasses" },
                Catalogue.Items.Where(i => i.Plural).Select(i => i.Id));
        }

        [Test]
        public void OnlyTheGhorma_IsSpecial()
        {
            CollectionAssert.AreEqual(new[] { Catalogue.Ghorma }, Catalogue.Items.Where(i => i.Special).Select(i => i.Id));
        }

        // Both hang from the same hand.
        [TestCase("extra_prayer_beads", Catalogue.Ghorma)]
        [TestCase(Catalogue.Ghorma, "extra_prayer_beads")]
        public void AHeldThing_TakesThePlaceOfTheOther(string first, string second)
        {
            Catalogue.TryGet(first, out ItemDef one);
            Catalogue.TryGet(second, out ItemDef two);
            Catalogue.TryGet("extra_gold_chain", out ItemDef chain);

            Look look = Look.Default.With(chain).With(one).With(two);

            Assert.IsFalse(look.Wears(first));
            Assert.IsTrue(look.Wears(second));
            Assert.IsTrue(look.Wears("extra_gold_chain"), "a necklace leaves the hand free");
        }

        [Test]
        public void TryGet_FindsKnownIds_AndRefusesTheRest()
        {
            Assert.IsTrue(Catalogue.TryGet("cap_red", out ItemDef red));
            Assert.AreEqual(ItemSlot.Cap, red.Slot);
            Assert.IsFalse(Catalogue.TryGet("no_such_item", out ItemDef none));
            Assert.IsNull(none);
            Assert.IsFalse(Catalogue.TryGet(null, out _));
        }
    }
}
