using System.Collections.Generic;
using System.Linq;

namespace Hidden.Core
{
    // Everything in the shop, in the order the cards show it; ids and prices follow the publishing sheet.
    public static class Catalogue
    {
        // The one item that changes how he stands, so other code asks for it by name.
        public const string Ghorma = "extra_the_ghorma";

        // One constant so the four paid tones cannot drift apart.
        const string TonePrice = "$1.99";

        static readonly ItemDef[] All =
        {
            new ItemDef("skin_tone_1", ItemSlot.Skin, Strings.Key.ItemTone1, null),
            new ItemDef("skin_tone_2", ItemSlot.Skin, Strings.Key.ItemTone2, TonePrice),
            new ItemDef("skin_tone_3", ItemSlot.Skin, Strings.Key.ItemTone3, TonePrice),
            new ItemDef("skin_tone_4", ItemSlot.Skin, Strings.Key.ItemTone4, TonePrice),
            new ItemDef("skin_tone_5", ItemSlot.Skin, Strings.Key.ItemTone5, TonePrice),
            new ItemDef("outfit_classic", ItemSlot.Outfit, Strings.Key.ItemClassic, null),
            new ItemDef("outfit_stripes", ItemSlot.Outfit, Strings.Key.ItemOldStripes, "$1.99", plural: true),
            new ItemDef("outfit_guard", ItemSlot.Outfit, Strings.Key.ItemFakeGuard, "$2.99"),
            new ItemDef("outfit_ninja", ItemSlot.Outfit, Strings.Key.ItemNinja, "$3.99"),
            new ItemDef("outfit_gold", ItemSlot.Outfit, Strings.Key.ItemGoldenPrisoner, "$4.99"),
            new ItemDef("outfit_cook", ItemSlot.Outfit, Strings.Key.ItemPrisonCook, null, byAd: true),
            new ItemDef("outfit_green", ItemSlot.Outfit, Strings.Key.ItemGreenSuit, null, byAd: true),
            new ItemDef("cap_none", ItemSlot.Cap, Strings.Key.ItemNoCap, null),
            new ItemDef("cap_red", ItemSlot.Cap, Strings.Key.ItemRedCap, "$0.99"),
            new ItemDef("cap_black", ItemSlot.Cap, Strings.Key.ItemBlackCap, "$0.99"),
            new ItemDef("cap_beanie", ItemSlot.Cap, Strings.Key.ItemBeanie, "$0.99"),
            new ItemDef("cap_bucket", ItemSlot.Cap, Strings.Key.ItemBucketHat, "$0.99"),
            new ItemDef("cap_gold", ItemSlot.Cap, Strings.Key.ItemGoldenCap, "$1.99"),
            new ItemDef("cap_paper", ItemSlot.Cap, Strings.Key.ItemPaperHat, null, byAd: true),
            new ItemDef("cap_headband", ItemSlot.Cap, Strings.Key.ItemHeadband, null, byAd: true),
            new ItemDef("cap_straw", ItemSlot.Cap, Strings.Key.ItemStrawHat, null, byAd: true),
            new ItemDef("extra_gold_chain", ItemSlot.Extra, Strings.Key.ItemGoldChain, "$1.99"),
            new ItemDef("extra_gold_bracelet", ItemSlot.Extra, Strings.Key.ItemGoldBracelet, "$0.99"),
            new ItemDef("extra_prayer_beads", ItemSlot.Extra, Strings.Key.ItemPrayerBeads, "$0.99", plural: true, held: true),
            new ItemDef("extra_gold_earring", ItemSlot.Extra, Strings.Key.ItemGoldEarring, "$0.99"),
            new ItemDef("extra_sunglasses", ItemSlot.Extra, Strings.Key.ItemSunglasses, "$0.99", plural: true),
            new ItemDef(Ghorma, ItemSlot.Extra, Strings.Key.ItemTheGhorma, "$7.77", held: true, special: true),
            new ItemDef("extra_scarf", ItemSlot.Extra, Strings.Key.ItemScarf, null, byAd: true),
            new ItemDef("extra_plaster", ItemSlot.Extra, Strings.Key.ItemPlaster, null, byAd: true),
            new ItemDef("extra_watch", ItemSlot.Extra, Strings.Key.ItemWatch, null, byAd: true),
        };

        static readonly Dictionary<string, ItemDef> ById = All.ToDictionary(i => i.Id);

        // Whatever is worn is kept, so every item is a one-time product.
        static readonly ProductDef[] Sold = All.Where(i => i.ProductId != null).Select(i => new ProductDef(i.ProductId, ProductKind.OneTime, i.EditorPrice)).ToArray();

        public static IReadOnlyList<ItemDef> Items => All;

        public static IReadOnlyList<ProductDef> Products => Sold;

        public static bool TryGet(string id, out ItemDef item)
        {
            if (id != null) return ById.TryGetValue(id, out item);
            item = null;
            return false;
        }

        // Nothing for a tab without a slot, so a loop over the tabs needs no special case.
        public static IEnumerable<ItemDef> InSlot(ItemSlot? slot) => All.Where(i => i.Slot == slot);

        // Extras have no default: nothing worn is the start.
        public static ItemDef Default(ItemSlot slot) => All.FirstOrDefault(i => i.Slot == slot && i.Free);
    }
}
