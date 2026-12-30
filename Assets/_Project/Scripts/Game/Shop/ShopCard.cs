using System;
using System.Linq;
using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // One item to tap: its picture, name and price, a green frame while selected and a tag while worn.
    sealed class ShopCard
    {
        // The part of the art a picture shows, in the concept's coordinates: y down, the neck at -28 and the soles at 31.
        static readonly Box Bust = new Box(-19f, -51f, 38f, 34f);
        static readonly Box WholeBody = new Box(-24f, -52f, 48f, 88f);
        static readonly Box CapView = new Box(-16f, -57f, 32f, 24f);
        static readonly Box ChainView = new Box(-13f, -30f, 26f, 24f);
        static readonly Box GlassesView = new Box(-12f, -43f, 24f, 16f);
        static readonly Box RoundIcon = new Box(-12f, -12f, 24f, 24f);
        static readonly Box BraceletIcon = new Box(-14f, -13f, 28f, 26f);
        static readonly Box BeadsIcon = new Box(-14f, -13f, 28f, 30f);
        static readonly Box GhormaIcon = new Box(-15f, -7.5f, 30f, 15f);
        static readonly Box WideHatView = new Box(-18f, -57f, 36f, 27f);
        static readonly Box ScarfView = new Box(-13f, -31f, 26f, 27f);
        static readonly Box PlasterIcon = new Box(-11f, -8.5f, 22f, 17f);
        static readonly Box WatchIcon = new Box(-12f, -13f, 24f, 26f);
        static readonly Box FootShadow = new Box(-17f, 27.4f, 34f, 7.2f);
        const float NeckY = -28f;
        const float SolesY = 31f;

        readonly ViewConfig view;
        readonly ShopArtSet art;
        readonly Image frame;
        readonly Image face;
        readonly RectTransform window;
        readonly Text name;
        readonly Text price;
        readonly Image tag;
        readonly Text tagLabel;
        // Null on every ordinary card.
        readonly Image special;
        readonly Text specialLabel;
        readonly FigurePicture figure;
        readonly Image footShadow;
        readonly Image icon;
        readonly Image adMark;
        readonly Box shown;
        readonly float iconY;
        ItemDef drawnSkin;
        ShopLayout layout;
        bool showsAd;

        public ItemDef Item { get; }
        public Button Button { get; }
        public bool Tagged => tag.gameObject.activeSelf;
        public string PriceText => price.text;

        public ShopCard(Transform parent, ItemDef item, ShopArtSet art, Sprite square, Font font, ViewConfig view, Action<string> tapped)
        {
            Item = item;
            this.art = art;
            this.view = view;
            frame = ShopUi.Picture(parent, item.Id, square, view.wallFront);
            Button = ShopUi.Press(frame, () => tapped(item.Id));
            face = ShopUi.Picture(frame.transform, "Face", square, view.wallFront);
            window = ShopUi.Node(frame.transform, "Picture");
            window.gameObject.AddComponent<RectMask2D>();

            if (item.Slot == ItemSlot.Skin || item.Slot == ItemSlot.Outfit)
            {
                shown = item.Slot == ItemSlot.Skin ? Bust : WholeBody;
                if (item.Slot == ItemSlot.Outfit) footShadow = ShopUi.Picture(window, "FootShadow", art.ui_disc, view.background);
                figure = new FigurePicture(window, "Figure", view.anim);
            }
            else icon = ShopUi.Picture(window, "Icon", IconOf(item, out shown, out iconY), Color.white);

            name = ShopUi.Label(frame.transform, "Name", font, view.text, TextAnchor.MiddleCenter);
            name.text = Strings.Get(item.NameKey);
            price = ShopUi.Label(frame.transform, "Price", font, view.shop.price, TextAnchor.MiddleCenter);
            if (item.ByAd) adMark = ShopUi.Picture(frame.transform, "AdMark", art.ui_play, Color.white);
            tag = ShopUi.Picture(frame.transform, "On", square, view.button);
            tagLabel = ShopUi.Label(tag.transform, "Label", font, view.buttonText, TextAnchor.MiddleCenter);
            tagLabel.text = Strings.Get(Strings.Key.On);
            ShopUi.Stretch(tagLabel.rectTransform);
            if (!item.Special) return;
            special = ShopUi.Picture(frame.transform, "Special", square, view.shop.special);
            specialLabel = ShopUi.Label(special.transform, "Label", font, view.buttonText, TextAnchor.MiddleCenter);
            specialLabel.text = Strings.Get(Strings.Key.Special);
            ShopUi.Stretch(specialLabel.rectTransform);
        }

        // Things too small on the body get a drawing of their own; the rest are shown as worn.
        Sprite IconOf(ItemDef item, out Box box, out float y)
        {
            y = 0f;
            box = RoundIcon;
            if (item.Free) return art.icon_none;
            switch (item.Id)
            {
                case "extra_gold_bracelet":
                    box = BraceletIcon;
                    return art.icon_bracelet;
                case "extra_prayer_beads":
                    box = BeadsIcon;
                    return art.icon_beads;
                case Catalogue.Ghorma:
                    box = GhormaIcon;
                    return art.icon_ghorma;
                case "extra_gold_earring":
                    return art.icon_earring;
                case "extra_plaster":
                    box = PlasterIcon;
                    return art.icon_plaster;
                case "extra_watch":
                    box = WatchIcon;
                    return art.icon_watch;
                case "extra_scarf":
                    box = ScarfView;
                    break;
                case "extra_gold_chain":
                    box = ChainView;
                    break;
                default:
                    box = item.Slot != ItemSlot.Cap ? GlassesView : item.ByAd ? WideHatView : CapView;
                    y = NeckY;
                    break;
            }
            return art.prisoner.wear.First(w => w.id == item.Id).front;
        }

        public void Refresh(ShopModel shop)
        {
            frame.color = shop.Selected == Item ? view.button : Item.Special ? view.shop.special : view.wallFront;
            tag.gameObject.SetActive(shop.Worn.Wears(Item.Id));
            bool owned = shop.Owns(Item.Id);
            showsAd = Item.ByAd && !owned;
            price.text = Item.Free ? Strings.Get(Strings.Key.Free) : owned ? Strings.Get(Strings.Key.Yours) : showsAd ? Strings.Get(Strings.Key.AdPrice) : shop.Price(Item.Id);
            price.color = owned ? view.button : showsAd ? view.shop.adFace : view.shop.price;
            PlacePrice();

            // Clothes are shown on the tone in the preview, tones in the plain clothes.
            ItemDef skin = Item.Slot == ItemSlot.Skin ? Item : shop.Shown.Skin;
            if (figure == null || skin == drawnSkin) return;
            drawnSkin = skin;
            figure.Show(art.prisoner.Dress(Look.Default.With(skin).With(Item)), Facing4.Front);
        }

        // An ad item's price is the play mark and "1 ad", the pair centred in the price line.
        void PlacePrice()
        {
            if (layout == null) return;
            Box line = layout.CardPrice;
            float size = layout.CardPriceFont * layout.Unit;
            if (adMark != null) adMark.gameObject.SetActive(showsAd);
            if (!showsAd)
            {
                ShopUi.Place(price, line, size);
                return;
            }
            price.fontSize = Mathf.RoundToInt(size);
            float markHeight = ShopLayout.PriceIconHeight * layout.Unit;
            float markWidth = markHeight * adMark.sprite.rect.width / adMark.sprite.rect.height;
            float gap = ShopLayout.PriceIconGap * layout.Unit;
            float width = price.preferredWidth;
            float left = line.X + (line.W - markWidth - gap - width) / 2f;
            ShopUi.Place(price, new Box(left + markWidth + gap, line.Y, width, line.H), size);
            Rect card = ((RectTransform)frame.transform).rect;
            ShopUi.Fit(adMark, markHeight / adMark.sprite.rect.height * adMark.sprite.pixelsPerUnit, left + markWidth / 2f - card.width / 2f, card.height / 2f - (line.Y + line.H / 2f));
        }

        public void Relayout(ShopLayout layout, int index)
        {
            this.layout = layout;
            ShopUi.Place(frame.rectTransform, layout.Card(index));
            float border = ShopLayout.CardBorder * layout.Unit;
            Box card = layout.Card(index);
            ShopUi.Place(face.rectTransform, new Box(border, border, card.W - 2f * border, card.H - 2f * border));
            Box picture = special != null ? layout.CardPictureUnderSpecial : layout.CardPicture;
            ShopUi.Place(window, picture);
            ShopUi.Place(name, layout.CardName, layout.CardNameFont * layout.Unit);
            PlacePrice();
            ShopUi.Place(tag.rectTransform, layout.CardTag);
            tagLabel.fontSize = Mathf.RoundToInt(layout.CardTagFont * layout.Unit);
            if (special != null)
            {
                ShopUi.Place(special.rectTransform, layout.CardSpecial);
                specialLabel.fontSize = tagLabel.fontSize;
            }

            float unit = Mathf.Min(picture.W / shown.W, picture.H / shown.H);
            float middleX = shown.X + shown.W / 2f;
            float middleY = shown.Y + shown.H / 2f;
            if (icon != null)
            {
                ShopUi.Fit(icon, unit, -middleX * unit, (middleY - iconY) * unit);
                return;
            }
            figure.Root.anchoredPosition = new Vector2(-middleX * unit, (middleY - SolesY) * unit);
            figure.Resize(unit);
            if (footShadow == null) return;
            footShadow.rectTransform.sizeDelta = new Vector2(FootShadow.W, FootShadow.H) * unit;
            footShadow.rectTransform.anchoredPosition = new Vector2(-middleX * unit, (middleY - FootShadow.Y - FootShadow.H / 2f) * unit);
        }
    }
}
