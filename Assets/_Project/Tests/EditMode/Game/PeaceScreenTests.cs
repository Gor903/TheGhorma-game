using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    // The test economy asks 8 for peace.
    public class PeaceScreenTests
    {
        const int Nico = 1;
        const int Price = 8;
        const float Eps = 0.5f;
        const float Tick = 1f / 60f;
        const float Huge = 1000f;
        const float MidFlight = 1.3f;

        PeaceScreen screen;
        PlayerSave save;
        ViewConfig view;
        string heard = "";

        void Scene(int money, float width = 1080f, float height = 2400f)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            screen = Object.FindAnyObjectByType<PeaceScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(screen, "the scene has no peace screen; run tools/bootstrap.sh setup");
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(width, height);
            view = AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath).view;
            save = new PlayerSave(new MemoryWardrobeStore { Text = "1|money=cash:" + money + "|trust=nico:0" }, TestEconomy.Def());
            heard = "";
            screen.GiftPressed += () => heard += "gift ";
            screen.WorkPressed += () => heard += "work ";
            screen.PeaceMade += () => heard += "peace ";
            screen.ThrownOut += () => heard += "out ";
            screen.Bind(save);
        }

        void Open(int money = 95, float width = 1080f, float height = 2400f)
        {
            Scene(money, width, height);
            screen.Open(Nico);
        }

        // What the home does with the press.
        void Pay()
        {
            Assert.IsTrue(save.MakePeace(Nico));
            screen.Give();
        }

        [Test]
        public void ItOpensAngry_WithTwoWaysOut()
        {
            Open();
            Assert.IsTrue(screen.IsOpen);
            Assert.AreEqual(Strings.Get(Strings.Key.PeaceGetOut), screen.SpeechText);
            Assert.AreEqual(Strings.Get(Strings.Key.PeaceNote), screen.NoteText);
            Assert.AreEqual(Strings.Get(Strings.Key.PeaceWork), screen.WorkText);
            Assert.AreEqual(0, screen.Marks.Lit);
            Assert.AreEqual(MoodPlay.SteamCount, TalkChecks.SteamShown(screen));
            Assert.IsFalse(screen.Paid);

            screen.GiftButton.onClick.Invoke();
            screen.WorkButton.onClick.Invoke();
            Assert.AreEqual("gift work ", heard, "the screen only says it; home moves the money");
        }

        [Test]
        public void WithoutMoney_TheGiftIsGrey_AndDoesNothing()
        {
            Open(Price - 1);
            Assert.IsFalse(screen.GiftButton.interactable);
            Assert.AreEqual(view.wall, screen.GiftColor);
            screen.GiftButton.onClick.Invoke();
            Assert.AreEqual("", heard);

            Open(Price);
            Assert.IsTrue(screen.GiftButton.interactable);
            Assert.AreEqual(view.button, screen.GiftColor);
        }

        [Test]
        public void TheGift_ShowsThePriceFromTheData()
        {
            Open();
            Assert.AreEqual(Strings.Get(Strings.Key.PeaceGift) + " " + MoneyText.Of(Price), screen.GiftText);
        }

        [Test]
        public void Back_StartsTheThrow()
        {
            Open();
            Vector2 stood = screen.PlayerPosition;

            screen.BackButton.onClick.Invoke();
            Assert.IsTrue(screen.Throwing);
            Assert.AreEqual("", heard, "he is only out when it is over");
            for (float t = 0f; t < ThrowPlay.End + Tick; t += Tick) screen.Step(Tick);

            Assert.AreEqual("out ", heard);
            Assert.Greater(screen.PlayerPosition.x, stood.x + 200f);
        }

        [Test]
        public void ThrownStraightAway_NeedsNoPress()
        {
            Scene(95);
            screen.OpenThrown(Nico);
            Assert.IsTrue(screen.IsOpen);
            Assert.IsTrue(screen.Throwing);
            screen.Step(Huge);
            Assert.AreEqual("out ", heard);
        }

        [Test]
        public void WhileThrowing_BackAndButtonsDoNothing()
        {
            Open();
            screen.BackButton.onClick.Invoke();
            screen.Step(MidFlight);
            Vector2 at = screen.PlayerPosition;

            screen.BackButton.onClick.Invoke();
            screen.GiftButton.onClick.Invoke();
            screen.WorkButton.onClick.Invoke();
            screen.Step(0f);

            Assert.AreEqual("", heard);
            Assert.AreEqual(at.x, screen.PlayerPosition.x, Eps, "a second press does not start it over");
        }

        [Test]
        public void WhileGiving_BackAndButtonsDoNothing()
        {
            Open();
            Pay();
            screen.Step(1f);
            screen.BackButton.onClick.Invoke();
            screen.GiftButton.onClick.Invoke();
            screen.WorkButton.onClick.Invoke();
            Assert.IsFalse(screen.Throwing);
            Assert.AreEqual("", heard);
        }

        [Test]
        public void TheGift_IsTaken_AndTheMarksFollow()
        {
            Open();
            Pay();
            Assert.IsTrue(screen.Paid);
            Assert.AreEqual(Strings.Get(Strings.Key.PeaceForMe), screen.SpeechText);
            Assert.AreEqual(MoneyText.Of(95 - Price), screen.BalanceText);
            Assert.AreEqual(0, screen.Marks.Lit);
            Assert.AreEqual(0, TalkChecks.SteamShown(screen));
            Assert.IsTrue(screen.PresentShown);

            screen.Step(GivePlay.AnswerAt + Tick);
            Assert.AreEqual(Strings.Get(Strings.Key.PeaceComeIn), screen.SpeechText);
            Assert.AreEqual(1, screen.Marks.Lit);
            Assert.AreEqual("", heard);

            screen.Step(GivePlay.End);
            Assert.AreEqual("peace ", heard);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OneHugeStep_EndsOnce(bool giving)
        {
            Open();
            if (giving) Pay();
            else screen.BackButton.onClick.Invoke();
            screen.Step(Huge);
            screen.Step(Huge);
            Assert.AreEqual(giving ? "peace " : "out ", heard);
        }

        [Test]
        public void ARelayoutMidThrow_KeepsTheTime()
        {
            Open();
            screen.BackButton.onClick.Invoke();
            screen.Step(MidFlight);
            Vector2 at = screen.PlayerPosition;

            screen.Relayout();

            Assert.AreEqual(at.x, screen.PlayerPosition.x, Eps);
            Assert.AreEqual(at.y, screen.PlayerPosition.y, Eps);
            Assert.IsTrue(screen.Throwing);
        }

        [Test]
        public void OpenedAgain_ItStartsOver()
        {
            Open();
            Vector2 stood = screen.PlayerPosition;
            screen.BackButton.onClick.Invoke();
            screen.Step(Huge);
            screen.Hide();

            screen.Open(Nico);

            Assert.IsFalse(screen.Throwing);
            Assert.AreEqual(stood.x, screen.PlayerPosition.x, Eps);
            Assert.AreEqual(Strings.Get(Strings.Key.PeaceGetOut), screen.SpeechText);
            Assert.IsTrue(screen.GiftButton.gameObject.activeInHierarchy);
        }

        static IEnumerable<string> Outfits => Catalogue.InSlot(ItemSlot.Outfit).Select(i => i.Id);

        [TestCaseSource(nameof(Outfits))]
        public void EveryLook_CanBeThrown(string outfit)
        {
            Scene(95);
            foreach (ItemDef cap in Catalogue.InSlot(ItemSlot.Cap))
            foreach (ItemDef tone in Catalogue.InSlot(ItemSlot.Skin))
            {
                Catalogue.TryGet(outfit, out ItemDef clothes);
                string what = outfit + " " + cap.Id + " " + tone.Id;
                screen.Wear(Look.Default.With(clothes).With(cap).With(tone));
                screen.OpenThrown(Nico);
                Assert.IsFalse(HeadName().StartsWith("scared"), what);
                screen.Step(MidFlight);
                StringAssert.StartsWith("scared_" + tone.Id + (outfit == "outfit_ninja" ? "_hood" : "_head"), HeadName(), what);
                foreach (string part in new[] { "NearArm", "FarArm", "Torso", "NearLeg", "FarLeg", "NearShoe", "FarShoe" })
                    Assert.IsTrue(Part(part).enabled && Part(part).sprite != null, what + " " + part);
            }
        }

        Image Part(string name) => screen.GetComponentsInChildren<Transform>().First(t => t.name == "Player").Find(name).GetComponent<Image>();

        string HeadName()
        {
            Assert.IsTrue(Part("Head").enabled);
            return Part("Head").sprite.name;
        }

        [TestCase(1080f, 2400f, 95)]
        [TestCase(1080f, 1920f, 95)]
        [TestCase(1080f, 2400f, 5)]
        [TestCase(1080f, 1920f, 5)]
        public void EveryText_FitsItsPlace(float width, float height, int money)
        {
            Open(money, width, height);
            TalkChecks.EveryTextFits(screen);
            if (money < Price) return;
            Pay();
            screen.Step(0f);
            TalkChecks.EveryTextFits(screen);
            screen.Step(GivePlay.AnswerAt + Tick);
            TalkChecks.EveryTextFits(screen);
        }

        [Test]
        public void WordsTooWideForTheirPlace_GetSmaller_AndAreAllThere()
        {
            Open();
            TalkChecks.TooWideWordsGetSmaller(screen, "SpeechWords", "Note", "WorkLabel");
        }

        // An Image allocates once, the first time it is ever hidden, so each scene is played through before it is measured.
        [Test]
        public void AFrame_DoesNotAllocate_FromTheStartOfASceneToItsEnd()
        {
            Open();
            Pay();
            screen.Step(Tick);
            Play(GivePlay.End);
            save.Disappoint(Nico);
            screen.Open(Nico);
            screen.BackButton.onClick.Invoke();
            Play(ThrowPlay.End);

            screen.Open(Nico);
            Assert.AreEqual(0L, Allocations.During(() => Play(1f)), "waiting");
            Pay();
            Assert.AreEqual(0L, Allocations.During(() => Play(GivePlay.End)), "giving");
            Assert.IsTrue(screen.Paid);
            save.Disappoint(Nico);
            screen.Open(Nico);
            screen.BackButton.onClick.Invoke();
            Assert.AreEqual(0L, Allocations.During(() => Play(ThrowPlay.End)), "throwing");
            Assert.IsTrue(screen.Throwing, "still in the scene, so all of it was measured");
        }

        // Up to the last frame before the end, since what the end tells is written down by the test itself.
        void Play(float seconds)
        {
            for (float t = 2f * Tick; t < seconds; t += Tick) screen.Step(Tick);
        }
    }
}
