using System;

namespace Hidden.Core
{
    // One thing the prisoner can wear; an item with no editor price is the free default of its slot.
    public sealed class ItemDef
    {
        public string Id { get; }
        public ItemSlot Slot { get; }
        public string NameKey { get; }
        // Shown by the fake store only; a player build asks the real store.
        public string EditorPrice { get; }
        // The name reads as plural, so "is yours" becomes "are yours".
        public bool Plural { get; }
        // Hangs from the left hand, which has room for one such thing.
        public bool Held { get; }
        // Stands out among the cards.
        public bool Special { get; }

        // Got by watching one ad, and never sold.
        public bool ByAd { get; }

        public bool Free => EditorPrice == null && !ByAd;
        // The store product is named like the item.
        public string ProductId => EditorPrice == null ? null : Id;

        public ItemDef(string id, ItemSlot slot, string nameKey, string editorPrice, bool plural = false, bool byAd = false, bool held = false,
            bool special = false)
        {
            if (byAd && editorPrice != null) throw new ArgumentException("'" + id + "' is either bought or got with an ad.");
            if (byAd && slot == ItemSlot.Skin) throw new ArgumentException("'" + id + "' is a skin colour, which is never got with an ad.");
            Id = id;
            Slot = slot;
            NameKey = nameKey;
            EditorPrice = editorPrice;
            Plural = plural;
            Held = held;
            Special = special;
            ByAd = byAd;
        }
    }
}
