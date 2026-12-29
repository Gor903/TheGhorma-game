using Hidden.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The money tab's ad to tap: a play mark, how many are left today and what it pays, a green frame while chosen.
    sealed class AdCardView
    {
        readonly ViewConfig view;
        readonly Image frame;
        readonly Image face;
        readonly Image play;
        readonly Image bill;
        readonly Text title;
        readonly Text left;
        readonly Text amount;

        public Button Button { get; }
        public string LeftText => left.text;

        public AdCardView(Transform parent, int pay, ShopArtSet art, Sprite square, Font font, ViewConfig view, UnityAction tapped)
        {
            this.view = view;
            frame = ShopUi.Picture(parent, "Ad", square, view.wallFront);
            Button = ShopUi.Press(frame, tapped);
            face = ShopUi.Picture(frame.transform, "Face", square, view.wallFront);
            play = ShopUi.Picture(frame.transform, "Play", art.ui_play, Color.white);
            title = ShopUi.Label(frame.transform, "Title", font, view.text, TextAnchor.MiddleLeft);
            title.text = Strings.Get(Strings.Key.WatchAnAd);
            left = ShopUi.Label(frame.transform, "Left", font, view.shop.muted, TextAnchor.MiddleLeft);
            bill = ShopUi.Picture(frame.transform, "Bill", art.ui_bill, Color.white);
            amount = ShopUi.Label(frame.transform, "Amount", font, view.kit.money, TextAnchor.MiddleRight);
            amount.text = MoneyText.Gain(pay);
        }

        public void Refresh(ShopModel shop)
        {
            frame.color = shop.AdChosen ? view.button : view.wallFront;
            int? remaining = shop.AdsLeft;
            left.text = remaining.HasValue ? Strings.Get(Strings.Key.AdsLeft, remaining.Value, shop.AdsPerDay) : Strings.Get(Strings.Key.AdsConnect);
        }

        public void Relayout(ShopLayout layout)
        {
            float unit = layout.Unit;
            Box card = layout.AdCard;
            float border = ShopLayout.CardBorder * unit;
            ShopUi.Place(frame.rectTransform, card);
            ShopUi.Place(face.rectTransform, new Box(border, border, card.W - 2f * border, card.H - 2f * border));

            Box mark = layout.AdPlay;
            ShopUi.Fit(play, mark.H / ShopLayout.PlayArtHeight, mark.X + mark.W / 2f - card.W / 2f, card.H / 2f - mark.Y - mark.H / 2f);
            ShopUi.Place(title, layout.AdTitle, ShopLayout.AdTitleFont * unit);
            ShopUi.Place(left, layout.AdLeft, ShopLayout.AdLeftFont * unit);

            Box box = layout.AdAmount;
            ShopUi.Place(amount, box, ShopLayout.AdAmountFont * unit);
            float billLeft = box.Right - amount.preferredWidth - (ShopLayout.BillGap + ShopLayout.BalanceBillWidth) * unit;
            ShopUi.PlaceBill(bill, ShopLayout.BalanceBillWidth, unit, billLeft + ShopLayout.BalanceBillWidth * unit / 2f, box.Y + box.H / 2f);
        }
    }
}
