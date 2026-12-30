using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // One who gives without a price: a friend with a thing and a story, or the strong one who offers to keep the others quiet.
    public sealed class FriendScreen : TalkScreen
    {
        enum Scene { Talk, Rules, Asking, Done }

        sealed class Choice
        {
            public Image Face;
            public Text Label;
            public Button Press;
        }

        Image window, prop, row, rowIcon, payBill;
        Text note, rowText, rules, payPrice;
        Choice together, favor, story, pay, work, no, go, notNow, ok;
        Scene scene;
        // Seconds in which presses do nothing, so a double tap takes and closes nothing by itself.
        float quiet;

        public event Action FavorPressed;
        public event Action StoryPressed;
        // He is asked to come along, and the player has read the rules.
        public event Action TogetherPressed;
        public event Action TogetherAgreed;
        public event Action PayPressed;
        public event Action WorkPressed;
        public event Action RefusePressed;

        // What he asked for is settled, so leaving takes his bubble away.
        public bool Paid { get; private set; }
        public int Room => room;
        public Button FavorButton => favor.Press;
        public Button StoryButton => story.Press;
        public Button TogetherButton => together.Press;
        public Button GoButton => go.Press;
        public Button NotNowButton => notNow.Press;
        public Button PayButton => pay.Press;
        public Button WorkButton => work.Press;
        public Button NoButton => no.Press;
        public Button OkButton => ok.Press;
        public string FavorText => favor.Label.text;
        public Color FavorColor => favor.Face.color;
        public Color TogetherColor => together.Face.color;
        public Color StoryColor => story.Face.color;
        public string TogetherText => together.Label.text;
        public string RulesText => rules.gameObject.activeSelf ? rules.text : "";
        public string PayText => pay.Label.text + " " + payPrice.text;
        public Color PayColor => pay.Face.color;
        public string NoteText => note.text;
        public string RowText => rowText.text;
        public bool RowShown => row.gameObject.activeSelf;

        FriendLayout Own => (FriendLayout)layout;

        bool GoesTogether => save.EscapesWith(room);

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

        // What the player should know before the first escape with anybody.
        public void ShowRules()
        {
            scene = Scene.Rules;
            string name = Roster.Name(room);
            rules.text = string.Join("\n\n", Strings.Get(Strings.Key.TogetherHint, name), Strings.Get(Strings.Key.TogetherSeen, name),
                Strings.Get(Strings.Key.TogetherBothLose), Strings.Get(Strings.Key.TogetherDoor));
            Show(Strings.Get(Strings.Key.TogetherReady), "", null, "");
            PlaceOwn();
        }

        // Called once it is paid for and saved.
        public void ShowProtected()
        {
            Paid = true;
            scene = Scene.Done;
            ShowBalance();
            bool untilWin = save.ProtectedUntilWin;
            Show(Strings.Get(untilWin ? Strings.Key.ProtectionYesWin : Strings.Key.ProtectionYes), Strings.Get(untilWin ? Strings.Key.ProtectionNoteWin : Strings.Key.ProtectionNote), null, "");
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
            rules = Words(content, "Rules", view.text, TextAnchor.MiddleLeft);
            together = NewChoice("Together", view.button, view.buttonText, "", () => TogetherPressed?.Invoke());
            favor = NewChoice("Favor", view.button, view.buttonText, "", () => FavorPressed?.Invoke());
            story = NewChoice("Story", view.wall, view.text, Strings.Get(Strings.Key.StoryAsk), () => StoryPressed?.Invoke());
            pay = NewChoice("Pay", view.button, view.buttonText, Strings.Get(Strings.Key.ProtectionPay), PressPay);
            payBill = ShopUi.Picture(pay.Face.transform, "PayBill", art.ui_bill, Color.white);
            payPrice = Words(pay.Face.transform, "PayPrice", view.buttonText, TextAnchor.MiddleCenter, MoneyText.Of(save.Economy.relations.protection.price));
            work = NewChoice("Work", view.wall, view.text, Strings.Get(Strings.Key.ProtectionWork), () => WorkPressed?.Invoke());
            no = NewChoice("No", view.wall, view.text, Strings.Get(Strings.Key.ProtectionNo), () => RefusePressed?.Invoke());
            go = NewChoice("Go", view.button, view.buttonText, Strings.Get(Strings.Key.TogetherGo), () => TogetherAgreed?.Invoke());
            notNow = NewChoice("NotNow", view.wall, view.text, Strings.Get(Strings.Key.HelpLater), () => OpenTalk(room));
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
            ShopUi.Place(rules, own.Rules, FriendLayout.RulesFont * unit);
            Box frame = own.Row;
            Box icon = own.RowIcon;
            ShopUi.Place(row.rectTransform, frame);
            ShopUi.Fit(rowIcon, FriendLayout.IconPixels / FriendLayout.IconArtUnits * unit, icon.X + icon.W / 2f - frame.W / 2f, frame.H / 2f - (icon.Y + icon.H / 2f));
            ShopUi.Place(rowText, own.RowText, FriendLayout.RowFont * unit);
            Arrange();
        }

        // What he still has to offer, from the lowest place up; OK is the way out once he has nothing to give or to tell.
        void Arrange()
        {
            bool asks = scene == Scene.Asking;
            bool talks = scene == Scene.Talk;
            bool explains = scene == Scene.Rules;
            KitItem? item = talks ? save.FavorFrom(room) : null;
            bool tells = talks && save.HasStory(room);
            bool leaves = talks && GoesTogether;
            if (item.HasValue) favor.Label.text = Strings.Get(Strings.Key.FavorAsk, NameOf(item.Value));
            // Two green buttons would compete, and the escape is the bigger offer.
            favor.Face.color = leaves ? view.wall : view.button;
            favor.Label.color = leaves ? view.text : view.buttonText;
            if (leaves) together.Label.text = Strings.Get(Strings.Key.TogetherAsk, Roster.Name(room));
            rules.gameObject.SetActive(explains);
            int slot = 0;
            Put(notNow, explains, ref slot);
            Put(go, explains, ref slot);
            Put(ok, !asks && !explains && !item.HasValue && !tells, ref slot);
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
