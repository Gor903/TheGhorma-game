using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // One who gives without a price: a friend with a thing and a story, or the strong one who offers to keep the others quiet.
    public sealed class FriendScreen : TalkScreen
    {
        enum Scene { Talk, Asking, Done }

        sealed class Choice
        {
            public Image Face;
            public Text Label;
            public Button Press;
        }

        Image window, prop, row, rowIcon, payBill;
        Text note, rowText, payPrice;
        Choice together, favor, story, pay, work, no, ok;
        Scene scene;
        // Seconds in which presses do nothing, so a double tap takes and closes nothing by itself.
        float quiet;

        public event Action FavorPressed;
        public event Action StoryPressed;
        public event Action PayPressed;
        public event Action WorkPressed;
        public event Action RefusePressed;

        // What he asked for is settled, so leaving takes his bubble away.
        public bool Paid { get; private set; }
        public int Room => room;
        public Button FavorButton => favor.Press;
        public Button StoryButton => story.Press;
        public Button TogetherButton => together.Press;
        public Button PayButton => pay.Press;
        public Button WorkButton => work.Press;
        public Button NoButton => no.Press;
        public Button OkButton => ok.Press;
        public string FavorText => favor.Label.text;
        public string PayText => pay.Label.text + " " + payPrice.text;
        public Color PayColor => pay.Face.color;
        public string NoteText => note.text;
        public string RowText => rowText.text;
        public bool RowShown => row.gameObject.activeSelf;

        FriendLayout Own => (FriendLayout)layout;

        // The escape together gets its row here.
        bool GoesTogether => false;

        protected override TalkLayout NewLayout(float width, float height) => new FriendLayout(width, height);

        protected override FigurePicture.ArmTurns Arms => default;

        public void OpenTalk(int prisoner)
        {
            Begin(prisoner, Scene.Talk);
            KitItem? item = save.FavorFrom(prisoner);
            Show(Strings.Get(Strings.Key.TalkHello), item.HasValue ? Strings.Get(Strings.Key.FavorOffer) : "", item, item.HasValue ? NameOf(item.Value) : "");
            OpenFor(prisoner);
        }

        // He came with it himself: money, a job or a no.
        public void OpenProtection(int prisoner)
        {
            Begin(prisoner, Scene.Asking);
            Show(Strings.Get(Strings.Key.ProtectionAsk), save.MindsANo ? Strings.Get(Strings.Key.ProtectionAskNote) : "", null, "");
            OpenFor(prisoner);
        }

        // Called once it is paid for and saved.
        public void ShowProtected()
        {
            Paid = true;
            scene = Scene.Done;
            ShowBalance();
            Show(Strings.Get(Strings.Key.ProtectionYes), Strings.Get(save.ProtectedUntilWin ? Strings.Key.ProtectionNoteWin : Strings.Key.ProtectionNote), null, "");
            PlaceOwn();
        }

        void Begin(int prisoner, Scene first)
        {
            Paid = false;
            scene = first;
            prop.sprite = prisonArt.inmates[prisoner - 1].prop;
        }

        // Called once the thing is his and saved.
        public void ShowFavor(KitItem item)
        {
            Show(Strings.Get(Strings.Key.FavorGiven), Strings.Get(Strings.Key.FavorPayBack), item, Strings.Get(Strings.Key.FavorGot, NameOf(item)));
            PlaceOwn();
        }

        // Called once the story counts as told and is saved.
        public void ShowStory()
        {
            Show(Roster.Story(room), Strings.Get(Strings.Key.StoryWay), null, "");
            PlaceOwn();
        }

        static string NameOf(KitItem item) => Strings.Get(KitCatalogue.Of(item).NameKey);

        void Show(string says, string below, KitItem? item, string rowWords)
        {
            Say(says);
            note.text = below;
            row.gameObject.SetActive(item.HasValue);
            if (item.HasValue) rowIcon.sprite = art.Of(item.Value);
            rowText.text = rowWords;
            quiet = view.prison.outcomeOkSeconds;
        }

        public override void Step(float dt)
        {
            base.Step(dt);
            if (quiet > 0f) quiet -= dt;
        }

        protected override void BuildStage()
        {
            window = ShopUi.Picture(content, "Window", art.stage_window, Color.white);
            prop = ShopUi.Picture(content, "Prop", null, Color.white);
        }

        protected override void BuildOwn()
        {
            note = Words(content, "Note", view.shop.muted, TextAnchor.MiddleCenter);
            row = ShopUi.Picture(content, "Row", square, view.wallFront);
            rowIcon = ShopUi.Picture(row.transform, "RowIcon", null, Color.white);
            rowText = Words(row.transform, "RowText", view.text, TextAnchor.MiddleLeft);
            together = NewChoice("Together", view.button, view.buttonText, "", () => { });
            favor = NewChoice("Favor", view.button, view.buttonText, "", () => FavorPressed?.Invoke());
            story = NewChoice("Story", view.wall, view.text, Strings.Get(Strings.Key.StoryAsk), () => StoryPressed?.Invoke());
            pay = NewChoice("Pay", view.button, view.buttonText, Strings.Get(Strings.Key.ProtectionPay), PressPay);
            payBill = ShopUi.Picture(pay.Face.transform, "PayBill", art.ui_bill, Color.white);
            payPrice = Words(pay.Face.transform, "PayPrice", view.buttonText, TextAnchor.MiddleCenter, MoneyText.Of(save.Economy.relations.protection.price));
            work = NewChoice("Work", view.wall, view.text, Strings.Get(Strings.Key.ProtectionWork), () => WorkPressed?.Invoke());
            no = NewChoice("No", view.wall, view.text, Strings.Get(Strings.Key.ProtectionNo), () => RefusePressed?.Invoke());
            ok = NewChoice("Ok", view.button, view.buttonText, Strings.Get(Strings.Key.Ok), Leave);
        }

        void PressPay()
        {
            if (save.CanPayProtection) PayPressed?.Invoke();
        }

        Choice NewChoice(string name, Color face, Color text, string words, Action pressed)
        {
            var choice = new Choice { Face = ShopUi.Picture(content, name, square, face) };
            choice.Press = ShopUi.Press(choice.Face, () =>
            {
                if (quiet <= 0f) pressed();
            });
            choice.Label = Words(choice.Face.transform, name + "Label", text, TextAnchor.MiddleCenter, words);
            return choice;
        }

        protected override void PlaceOwn()
        {
            FriendLayout own = Own;
            float unit = layout.Unit;
            PlaceAt(window, own.Window, TalkLayout.WindowUnit * unit);
            PlaceAt(prop, own.Prop, FriendLayout.PropUnit * unit);
            ShopUi.Place(note, own.Note, FriendLayout.NoteFont * unit);
            Box frame = own.Row;
            Box icon = own.RowIcon;
            ShopUi.Place(row.rectTransform, frame);
            ShopUi.Fit(rowIcon, FriendLayout.IconPixels / FriendLayout.IconArtUnits * unit, icon.X + icon.W / 2f - frame.W / 2f, frame.H / 2f - (icon.Y + icon.H / 2f));
            ShopUi.Place(rowText, own.RowText, FriendLayout.RowFont * unit);
            Arrange();
        }

        // What he still has to offer, from the lowest place up; with nothing left there is only OK.
        void Arrange()
        {
            bool asks = scene == Scene.Asking;
            bool talks = scene == Scene.Talk;
            KitItem? item = talks ? save.FavorFrom(room) : null;
            bool tells = talks && save.HasStory(room);
            bool leaves = talks && GoesTogether;
            if (item.HasValue) favor.Label.text = Strings.Get(Strings.Key.FavorAsk, NameOf(item.Value));
            int slot = 0;
            Put(ok, !asks && !item.HasValue && !tells && !leaves, ref slot);
            Put(no, asks, ref slot);
            Put(work, asks, ref slot);
            Put(pay, asks, ref slot);
            if (asks) PlacePay();
            Put(story, tells, ref slot);
            Put(favor, item.HasValue, ref slot);
            Put(together, leaves, ref slot);
        }

        // Grey when he cannot pay.
        void PlacePay()
        {
            bool able = save.CanPayProtection;
            pay.Face.color = able ? view.button : view.wall;
            pay.Press.interactable = able;
            pay.Label.color = payPrice.color = able ? view.buttonText : view.shop.muted;
            payBill.color = able ? Color.white : Faded(Color.white);
            Rect face = pay.Face.rectTransform.rect;
            PlacePriced(new Box(0f, 0f, face.width, face.height), pay.Label, payBill, payPrice);
        }

        void Put(Choice choice, bool shown, ref int slot)
        {
            choice.Face.gameObject.SetActive(shown);
            if (!shown) return;
            Box face = Own.Slot(slot++);
            ShopUi.Place(choice.Face.rectTransform, face);
            ShopUi.Place(choice.Label, new Box(0f, 0f, face.W, face.H), TalkLayout.ButtonFont * layout.Unit);
        }
    }
}
