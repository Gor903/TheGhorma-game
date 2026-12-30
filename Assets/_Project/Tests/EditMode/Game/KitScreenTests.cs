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
    public class KitScreenTests
    {
        KitScreen screen;
        MemoryWardrobeStore store;
        PlayerSave save;

        void Open(string money, string trust = null, float height = 2400f, EconomyDef def = null)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            screen = Object.FindAnyObjectByType<KitScreen>(FindObjectsInactive.Include);
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1080f, height);
            store = new MemoryWardrobeStore { Text = "1|money=" + money + (trust == null ? "" : "|trust=" + trust) };
            save = new PlayerSave(store, def ?? TestEconomy.Def());
            screen.Bind(new KitModel(save));
            screen.Open();
        }

        [Test]
        public void EveryCard_ShowsItsPrice_AndCanBeBought()
        {
            Open("cash:100");
            Assert.AreEqual("100", screen.BalanceText);
            foreach (KitItemDef item in KitCatalogue.All)
            {
                Assert.AreEqual(MoneyText.Of(TestEconomy.Def().Price(item.Item)), screen.PriceText(item.Item), item.Id);
                screen.CardButton(item.Item).onClick.Invoke();
                Assert.IsTrue(screen.BuyButton.interactable, item.Id);
            }
        }

        [Test]
        public void WithSlick_TheOldPriceIsStruckThrough()
        {
            Open("cash:100", "told:524287,slick:4");
            Assert.AreEqual("9", screen.PriceText(KitItem.Knife));
            Assert.AreEqual("13", screen.OldPriceText(KitItem.Knife));
            Assert.IsTrue(screen.StrikeShown(KitItem.Knife));

            Open("cash:100");
            Assert.AreEqual("13", screen.PriceText(KitItem.Knife));
            Assert.AreEqual("", screen.OldPriceText(KitItem.Knife));
            Assert.IsFalse(screen.StrikeShown(KitItem.Knife));
        }

        [Test]
        public void APriceThatChanges_ShowsOnTheNextOpen()
        {
            Open("cash:100", "told:524287,slick:3");
            Assert.AreEqual("13", screen.PriceText(KitItem.Knife));
            screen.Hide();

            Assert.IsTrue(Roster.TryRoom("slick", out int slick));
            save.Befriend(slick, 4);
            screen.Open();

            Assert.AreEqual("9", screen.PriceText(KitItem.Knife));
            Assert.AreEqual("13", screen.OldPriceText(KitItem.Knife));
            Assert.IsTrue(screen.StrikeShown(KitItem.Knife));
        }

        // The shipped gun costs 160 instead of 200, the widest pair there is.
        [TestCase(2400f, false)]
        [TestCase(1920f, false)]
        [TestCase(2400f, true)]
        [TestCase(1920f, true)]
        public void TheOldPrice_StandsBesideTheNewOne_InsideTheCard(float height, bool shipped)
        {
            EconomyDef def = shipped ? JsonUtility.FromJson<EconomyDef>(AssetDatabase.LoadAssetAtPath<TextAsset>(SceneBuilder.EconomyPath).text) : TestEconomy.Def();
            Open("cash:1000", "told:524287,slick:5", height, def);
            if (shipped) Assert.AreEqual(("160", "200"), (screen.PriceText(KitItem.Gun), screen.OldPriceText(KitItem.Gun)));
            float unit = new KitScreenLayout(1080f, height).Unit;
            Canvas.ForceUpdateCanvases();
            foreach (Text old in screen.GetComponentsInChildren<Text>().Where(t => t.name == "OldPrice"))
            {
                RectTransform card = (RectTransform)old.transform.parent;
                Text price = card.Find("Price").GetComponent<Text>();
                Assert.AreNotEqual("", old.text, card.name);
                float inner = card.rect.width - 2f * KitScreenLayout.CardBorder * unit;
                float bill = (63f + 14f + 14f) * unit;
                Assert.LessOrEqual(bill + price.preferredWidth + old.preferredWidth, inner, card.name + ": the bill, the price and the old one in a row");
                Assert.Less(CentreX(price), CentreX(old), card.name + ": the old price is on the right");
            }
        }

        [Test]
        public void Buying_ShowsTheItem_AndPacksIt()
        {
            Open("cash:20");
            screen.CardButton(KitItem.Shock).onClick.Invoke();
            Assert.AreEqual("Buy for " + TestEconomy.ShockPrice, screen.BuyText);
            Assert.AreEqual("", screen.TagText(KitItem.Shock));
            Assert.AreEqual("", screen.ChoiceText);

            screen.BuyButton.onClick.Invoke();

            Assert.AreEqual((20 - TestEconomy.ShockPrice).ToString(), screen.BalanceText);
            Assert.AreEqual("You have 1", screen.TagText(KitItem.Shock));
            Assert.AreEqual("Taking 1", screen.TakenText(KitItem.Shock));
            Assert.AreEqual("Leave behind", screen.ChoiceText);
            Assert.IsFalse(screen.BuyButton.interactable, "9 is too little for a second one");
            Assert.AreEqual(1, store.Saves);

            screen.ChoiceButton.onClick.Invoke();
            Assert.AreEqual("", screen.TakenText(KitItem.Shock));
        }

        [Test]
        public void EveryText_FitsItsPlace()
        {
            Open("cash:1000,bottle:5,shock:5,take:bottle.shock");
            Canvas.ForceUpdateCanvases();
            foreach (Text text in screen.GetComponentsInChildren<Text>())
            {
                if (text.text.Length == 0) continue;
                Rect box = text.rectTransform.rect;
                if (text.resizeTextForBestFit) Assert.IsTrue(ShowsAll(text), text.name + ": " + text.text);
                else if (text.horizontalOverflow == HorizontalWrapMode.Overflow) Assert.LessOrEqual(text.preferredWidth, box.width + 1f, text.name + ": " + text.text);
                else Assert.LessOrEqual(text.preferredHeight, box.height + 1f, text.name + ": " + text.text);
            }
        }

        [Test]
        public void EveryText_FitsItsPlace_WithTheOldPrices()
        {
            Open("cash:1000,bottle:5,shock:5,take:bottle.shock", "told:524287,slick:4");
            Canvas.ForceUpdateCanvases();
            foreach (Text text in screen.GetComponentsInChildren<Text>())
            {
                if (text.text.Length == 0) continue;
                Rect box = text.rectTransform.rect;
                if (text.resizeTextForBestFit) Assert.IsTrue(ShowsAll(text), text.name + ": " + text.text);
                else if (text.horizontalOverflow == HorizontalWrapMode.Overflow) Assert.LessOrEqual(text.preferredWidth, box.width + 1f, text.name + ": " + text.text);
                else Assert.LessOrEqual(text.preferredHeight, box.height + 1f, text.name + ": " + text.text);
            }
        }

        [Test]
        public void TheLongestInfo_FitsItsPlace()
        {
            Open("cash:0");
            foreach (KitItemDef item in KitCatalogue.All)
            {
                screen.CardButton(item.Item).onClick.Invoke();
                Canvas.ForceUpdateCanvases();
                Text info = screen.GetComponentsInChildren<Text>().First(t => t.name == "Info");
                Assert.IsTrue(ShowsAll(info), item.Id);
            }
        }

        // A longer text stands in for a phone's wider font.
        [Test]
        public void WordsTooWideForTheirPlace_GetSmaller_AndAreAllThere()
        {
            Open("cash:0");
            Text info = screen.GetComponentsInChildren<Text>().First(t => t.name == "Info");
            info.text = info.text + " " + info.text;
            Assert.Greater(info.preferredHeight, info.rectTransform.rect.height, "the setup needs a text that does not fit");
            Assert.IsTrue(ShowsAll(info));
        }

        static float CentreX(Text text)
        {
            var corners = new Vector3[4];
            text.rectTransform.GetWorldCorners(corners);
            return (corners[0].x + corners[2].x) / 2f;
        }

        static bool ShowsAll(Text text)
        {
            var drawn = new TextGenerator();
            drawn.Populate(text.text, text.GetGenerationSettings(text.rectTransform.rect.size));
            return drawn.characterCountVisible == text.text.Length;
        }
    }
}
