using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    // The test economy has Ed give a smoke can from trust 3 on, when everybody also tells his story.
    public class FriendScreenTests
    {
        const int Nico = 1;
        const int Sam = 5;
        const int Ed = 9;
        const float Later = 10f;
        const int Today = 100;

        sealed class SettableDay : IDaySource
        {
            public int? Today { get; set; }
        }

        FriendScreen screen;
        PlayerSave save;
        int favors;
        int stories;
        int left;

        void Open(int room, string trust, float width = 1080f, float height = 2400f, string money = "95", int? today = Today)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            screen = TalkScreen.Beside<FriendScreen>(Outcome);
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(width, height);
            save = new PlayerSave(new MemoryWardrobeStore { Text = "1|money=cash:" + money + "|trust=" + trust }, TestEconomy.Def(), new SettableDay { Today = today });
            favors = stories = left = 0;
            screen.FavorPressed += () => favors++;
            screen.StoryPressed += () => stories++;
            screen.Left += () => left++;
            screen.Bind(save);
            screen.OpenTalk(room);
        }

        static OutcomeScreen Outcome => Object.FindAnyObjectByType<OutcomeScreen>(FindObjectsInactive.Include);

        static bool Shown(Button button) => button.gameObject.activeSelf;

        void Favor()
        {
            Assert.IsTrue(save.TakeFavor(Ed));
            screen.ShowFavor(KitItem.Smoke);
        }

        void Story()
        {
            Assert.IsTrue(save.HearStory(screen.Room));
            screen.ShowStory();
        }

        [Test]
        public void WithBoth_BothAreOffered()
        {
            Open(Ed, "ed:3");
            Assert.IsTrue(screen.IsOpen);
            Assert.AreEqual(("Hey, friend. What do you need?", "Quiet Ed"), (screen.SpeechText, screen.NameText));
            Assert.AreEqual(Strings.Get(Strings.Key.FavorOffer), screen.NoteText);
            Assert.AreEqual((true, "Smoke can"), (screen.RowShown, screen.RowText));
            Assert.AreEqual("Ask for: Smoke can", screen.FavorText);
            Assert.AreEqual((true, true, false), (Shown(screen.FavorButton), Shown(screen.StoryButton), Shown(screen.OkButton)));
            Assert.Greater(screen.FavorButton.transform.position.y, screen.StoryButton.transform.position.y);

            screen.FavorButton.onClick.Invoke();
            screen.StoryButton.onClick.Invoke();
            Assert.AreEqual((0, 0), (favors, stories), "the second tap on the button that opened this presses nothing");
            screen.Step(Later);
            screen.FavorButton.onClick.Invoke();
            screen.StoryButton.onClick.Invoke();
            Assert.AreEqual((1, 1), (favors, stories));
        }

        [Test]
        public void OnlyAStory_HasNoRow()
        {
            Open(Nico, "nico:3");
            Assert.AreEqual((false, ""), (screen.RowShown, screen.NoteText));
            Assert.AreEqual((false, true, false), (Shown(screen.FavorButton), Shown(screen.StoryButton), Shown(screen.OkButton)));
        }

        [Test]
        public void AfterTheFavor_HeSaysWhatIsOwed()
        {
            Open(Ed, "ed:3");
            Favor();
            Assert.AreEqual(Strings.Get(Strings.Key.FavorGiven), screen.SpeechText);
            Assert.AreEqual(Strings.Get(Strings.Key.FavorPayBack), screen.NoteText);
            Assert.AreEqual((true, "You got: Smoke can"), (screen.RowShown, screen.RowText));
            Assert.AreEqual((false, true, false), (Shown(screen.FavorButton), Shown(screen.StoryButton), Shown(screen.OkButton)), "the story is left");
        }

        [Test]
        public void AfterTheStory_TheWayIsTold()
        {
            Open(Ed, "ed:3");
            Story();
            Assert.AreEqual(Roster.Story(Ed), screen.SpeechText);
            Assert.AreEqual(Strings.Get(Strings.Key.StoryWay), screen.NoteText);
            Assert.IsFalse(screen.RowShown);
            Assert.AreEqual((true, false, false), (Shown(screen.FavorButton), Shown(screen.StoryButton), Shown(screen.OkButton)));
        }

        [Test]
        public void WhenNothingIsLeft_OkCloses()
        {
            Open(Ed, "ed:3");
            Favor();
            Story();
            Assert.AreEqual((false, false, true), (Shown(screen.FavorButton), Shown(screen.StoryButton), Shown(screen.OkButton)));
            screen.Step(Later);
            screen.OkButton.onClick.Invoke();
            Assert.AreEqual(1, left);
        }

        [Test]
        public void ADoubleTap_DoesNotCloseTheStory()
        {
            Open(Nico, "nico:3");
            Story();
            Assert.IsTrue(Shown(screen.OkButton));
            screen.OkButton.onClick.Invoke();
            Assert.AreEqual(0, left, "OK lies where the story's button was");
            screen.BackButton.onClick.Invoke();
            Assert.AreEqual(1, left, "the arrow always works");
        }

        void OpenProtection(string money = "95", float width = 1080f, float height = 2400f, int? today = Today, int trust = 3)
        {
            Open(Sam, "nico:0,sam:" + trust, width, height, money, today);
            screen.Hide();
            screen.OpenProtection(Sam);
        }

        [Test]
        public void HisProtection_HasThreeAnswers()
        {
            OpenProtection();
            int payed = 0, worked = 0, refused = 0;
            screen.PayPressed += () => payed++;
            screen.WorkPressed += () => worked++;
            screen.RefusePressed += () => refused++;
            Assert.AreEqual(Strings.Get(Strings.Key.ProtectionAsk), screen.SpeechText);
            Assert.AreEqual(Strings.Get(Strings.Key.ProtectionAskNote), screen.NoteText);
            Assert.AreEqual((false, false), (screen.RowShown, screen.Paid));
            Assert.AreEqual("Pay 6", screen.PayText);
            Assert.AreEqual((true, true, true), (Shown(screen.PayButton), Shown(screen.WorkButton), Shown(screen.NoButton)));
            Assert.AreEqual((false, false, false), (Shown(screen.FavorButton), Shown(screen.StoryButton), Shown(screen.OkButton)), "his story waits for another time");
            Assert.Greater(screen.PayButton.transform.position.y, screen.WorkButton.transform.position.y);
            Assert.Greater(screen.WorkButton.transform.position.y, screen.NoButton.transform.position.y);

            foreach (Button button in new[] { screen.PayButton, screen.WorkButton, screen.NoButton }) button.onClick.Invoke();
            Assert.AreEqual((0, 0, 0), (payed, worked, refused), "the finger that walked here answers nothing");
            screen.Step(Later);
            foreach (Button button in new[] { screen.PayButton, screen.WorkButton, screen.NoButton }) button.onClick.Invoke();
            Assert.AreEqual((1, 1, 1), (payed, worked, refused));
        }

        [Test]
        public void TooPoor_PayIsGrey_AndWorkIsNot()
        {
            OpenProtection();
            Color able = screen.PayColor;
            Assert.IsTrue(screen.PayButton.interactable);

            OpenProtection("5");
            int payed = 0;
            screen.PayPressed += () => payed++;
            screen.Step(Later);
            screen.PayButton.onClick.Invoke();
            Assert.AreEqual((0, false, true), (payed, screen.PayButton.interactable, screen.WorkButton.interactable));
            Assert.AreNotEqual(able, screen.PayColor);
        }

        [Test]
        public void OnceProtected_ThereIsOnlyOk()
        {
            OpenProtection();
            Assert.IsTrue(save.PayProtection());
            screen.ShowProtected();
            Assert.AreEqual((true, "89"), (screen.Paid, screen.BalanceText));
            Assert.AreEqual(Strings.Get(Strings.Key.ProtectionYes), screen.SpeechText);
            Assert.AreEqual(Strings.Get(Strings.Key.ProtectionNote), screen.NoteText);
            Assert.AreEqual((false, false, false, true), (Shown(screen.PayButton), Shown(screen.WorkButton), Shown(screen.NoButton), Shown(screen.OkButton)));
            Assert.IsFalse(Shown(screen.StoryButton));

            screen.OpenTalk(Sam);
            Assert.AreEqual((false, false, true), (screen.Paid, Shown(screen.PayButton), Shown(screen.StoryButton)), "a talk after it is a talk");
        }

        [Test]
        public void WithoutADay_HeKeepsThemQuiet_UntilTheNextWin()
        {
            OpenProtection(today: null);
            Assert.IsTrue(save.PayProtection());
            screen.ShowProtected();
            Assert.AreEqual(Strings.Get(Strings.Key.ProtectionNoteWin), screen.NoteText);
            Assert.AreEqual("Good. Nobody says a word now.", screen.SpeechText, "he does not promise a day");
        }

        [Test]
        public void WhereANoCostsNothing_NothingIsSaidOfIt()
        {
            OpenProtection(trust: 1);
            Assert.AreEqual("", screen.NoteText);
            OpenProtection(trust: 2);
            Assert.AreEqual(Strings.Get(Strings.Key.ProtectionAskNote), screen.NoteText);
        }

        [TestCase(1080f, 2400f, Today)]
        [TestCase(1080f, 1920f, Today)]
        [TestCase(1080f, 2400f, null)]
        [TestCase(1080f, 1920f, null)]
        public void EveryTextOfTheProtection_Fits(float width, float height, int? today)
        {
            OpenProtection("1000", width, height, today);
            TalkChecks.EveryTextFits(screen);
            Assert.IsTrue(save.PayProtection());
            screen.ShowProtected();
            TalkChecks.EveryTextFits(screen);
        }

        [Test]
        public void OnlyAFullFriend_OffersToEscape()
        {
            Open(Nico, "nico:3");
            Assert.IsFalse(Shown(screen.TogetherButton));

            Open(Nico, "nico:4");
            int asked = 0;
            screen.TogetherPressed += () => asked++;
            Assert.AreEqual((true, "Escape with Nico"), (Shown(screen.TogetherButton), screen.TogetherText));
            Story();
            Assert.AreEqual((true, false, true), (Shown(screen.TogetherButton), Shown(screen.StoryButton), Shown(screen.OkButton)), "it stays when nothing else is left, and OK is the way out");
            Assert.Greater(screen.TogetherButton.transform.position.y, screen.OkButton.transform.position.y);
            screen.TogetherButton.onClick.Invoke();
            Assert.AreEqual(0, asked, "the tap on the story presses nothing here");
            screen.Step(Later);
            screen.TogetherButton.onClick.Invoke();
            Assert.AreEqual(1, asked);
            screen.OkButton.onClick.Invoke();
            Assert.AreEqual(1, left);
        }

        [Test]
        public void BesideTheEscape_AskingForAThingIsGrey()
        {
            Open(Ed, "ed:3");
            Assert.AreNotEqual(screen.StoryColor, screen.FavorColor, "alone it is the first thing to press");
            Color first = screen.FavorColor;

            Open(Ed, "ed:4");
            Assert.AreEqual(screen.StoryColor, screen.FavorColor);
            Assert.AreEqual(first, screen.TogetherColor);
        }

        [Test]
        public void WithAll_ThreeButtonsShareTheSlots()
        {
            Open(Ed, "ed:4");
            Assert.AreEqual((true, true, true, false), (Shown(screen.TogetherButton), Shown(screen.FavorButton), Shown(screen.StoryButton), Shown(screen.OkButton)));
            Assert.Greater(screen.TogetherButton.transform.position.y, screen.FavorButton.transform.position.y);
            Assert.Greater(screen.FavorButton.transform.position.y, screen.StoryButton.transform.position.y);
        }

        void Rules(int room, float width = 1080f, float height = 2400f)
        {
            Open(room, Roster.Ids[room] + ":4", width, height);
            screen.Step(Later);
            screen.ShowRules();
        }

        [Test]
        public void TheRules_AreShown_WithTwoAnswers()
        {
            Rules(Ed);
            Assert.AreEqual("I am ready. Let's get out of here together!", screen.SpeechText);
            Assert.AreEqual(string.Join("\n\n",
                "Quiet Ed walks behind you. You must both get out.",
                "Guards can see Quiet Ed too. Press \"Wait here\" to make him stay, and \"Come\" to call him.",
                "If a guard catches one of you, you both start again and lose a heart.",
                "The heavy door is a short way out. Only Big Sam can open it, when he is your best friend."), screen.RulesText);
            Assert.AreEqual((false, ""), (screen.RowShown, screen.NoteText));
            Assert.AreEqual((true, true), (Shown(screen.GoButton), Shown(screen.NotNowButton)));
            Assert.AreEqual((false, false, false, false), (Shown(screen.TogetherButton), Shown(screen.FavorButton), Shown(screen.StoryButton), Shown(screen.OkButton)));
            Assert.Greater(screen.GoButton.transform.position.y, screen.NotNowButton.transform.position.y);

            screen.Step(Later);
            screen.NotNowButton.onClick.Invoke();
            Assert.AreEqual((true, ""), (Shown(screen.TogetherButton), screen.RulesText), "back to the talk");
            Assert.AreEqual((false, false), (Shown(screen.GoButton), Shown(screen.NotNowButton)));
            Assert.AreEqual(Strings.Get(Strings.Key.TalkHello), screen.SpeechText);
            Assert.AreEqual(0, left);
        }

        [Test]
        public void ADoubleTap_DoesNotStartTheEscape()
        {
            Rules(Nico);
            int agreed = 0;
            screen.TogetherAgreed += () => agreed++;
            screen.GoButton.onClick.Invoke();
            screen.NotNowButton.onClick.Invoke();
            Assert.AreEqual((0, true), (agreed, Shown(screen.GoButton)));
            screen.Step(Later);
            screen.GoButton.onClick.Invoke();
            Assert.AreEqual(1, agreed);
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        public void EveryRule_Fits(float width, float height)
        {
            for (int room = 1; room < PrisonMap.Rooms; room++)
            {
                Rules(room, width, height);
                Assert.IsNotEmpty(screen.RulesText);
                TalkChecks.EveryTextFits(screen);
            }
            TalkChecks.TooWideWordsGetSmaller(screen, "Rules");
        }

        [Test]
        public void ItLiesOverTheOutcome_AndUnderTheKit()
        {
            Open(Ed, "ed:3");
            int here = screen.transform.GetSiblingIndex();
            Assert.AreSame(Outcome.transform.parent, screen.transform.parent);
            Assert.AreEqual(Outcome.transform.GetSiblingIndex() + 1, here);
            Assert.Less(here, Object.FindAnyObjectByType<KitScreen>(FindObjectsInactive.Include).transform.GetSiblingIndex());
            Assert.Less(here, Object.FindAnyObjectByType<ShopScreen>(FindObjectsInactive.Include).transform.GetSiblingIndex());
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        public void EveryText_Fits(float width, float height)
        {
            for (int room = 1; room < PrisonMap.Rooms; room++)
            {
                Open(room, Roster.Ids[room] + ":4", width, height);
                TalkChecks.EveryTextFits(screen);
                foreach (KitItemDef item in KitCatalogue.All)
                {
                    screen.ShowFavor(item.Item);
                    TalkChecks.EveryTextFits(screen);
                }
                Story();
                TalkChecks.EveryTextFits(screen);
            }
        }

        [Test]
        public void WordsTooWideForTheirPlace_GetSmaller_AndAreAllThere()
        {
            Open(Ed, "ed:3");
            TalkChecks.TooWideWordsGetSmaller(screen, "SpeechWords", "Note", "RowText", "FavorLabel", "StoryLabel");
        }
    }
}
