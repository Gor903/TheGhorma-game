using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // A friend the player talks to: a thing he gives for one job, and his story, each behind its own button.
    public sealed class FriendScreen : TalkScreen
    {
        sealed class Choice
        {
            public Image Face;
            public Text Label;
            public Button Press;
        }

        Image window, prop, row, rowIcon;
        Text note, rowText;
        Choice together, favor, story, ok;
        // Seconds in which presses do nothing, so a double tap takes and closes nothing by itself.
        float quiet;

        public event Action FavorPressed;
        public event Action StoryPressed;

        // What he asked for is settled, so leaving takes his bubble away.
        public bool Paid { get; private set; }
        public int Room => room;
        public Button FavorButton => favor.Press;
        public Button StoryButton => story.Press;
        public Button TogetherButton => together.Press;
        public Button OkButton => ok.Press;
        public string FavorText => favor.Label.text;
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
            Paid = false;
            prop.sprite = prisonArt.inmates[prisoner - 1].prop;
            KitItem? item = save.FavorFrom(prisoner);
            Show(Strings.Get(Strings.Key.TalkHello), item.HasValue ? Strings.Get(Strings.Key.FavorOffer) : "", item, item.HasValue ? NameOf(item.Value) : "");
            OpenFor(prisoner);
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
            ok = NewChoice("Ok", view.button, view.buttonText, Strings.Get(Strings.Key.Ok), Leave);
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
            KitItem? item = save.FavorFrom(room);
            bool tells = save.HasStory(room);
            if (item.HasValue) favor.Label.text = Strings.Get(Strings.Key.FavorAsk, NameOf(item.Value));
            int slot = 0;
            Put(ok, !item.HasValue && !tells && !GoesTogether, ref slot);
            Put(story, tells, ref slot);
            Put(favor, item.HasValue, ref slot);
            Put(together, GoesTogether, ref slot);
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
