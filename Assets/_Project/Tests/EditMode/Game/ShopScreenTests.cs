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
    public class ShopScreenTests
    {
        const float Slack = 0.05f;

        ShopScreen screen;
        ShopModel model;
        MemoryWardrobeStore store;

        void AssertHasTabs() => Assert.AreEqual(ShopTab.All.Count, screen.TabCount, "no tabs, so the loop would prove nothing");

        [SetUp]
        public void OpenTheShop()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            screen = Object.FindAnyObjectByType<ShopScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(screen, "the scene has no shop screen");
            Resize(1080f, 2400f);
            Use(new EditorPurchaseService());
        }

        // A canvas in the world has the size it is given, whatever window the tests run in.
        void Resize(float width, float height)
        {
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(width, height);
        }

        void Use(IPurchaseService purchases, string saved = null, IReadOnlyList<ShopTab> tabs = null, IAdService ads = null, IDaySource days = null)
        {
            store = new MemoryWardrobeStore { Text = saved };
            model = new ShopModel(new PlayerSave(store, TestEconomy.Def(), days), purchases, tabs, ads);
            screen.Bind(model);
            screen.Open();
        }

        sealed class Day : IDaySource
        {
            public int? Today { get; set; }
        }

        const int Today = 5;
        const int CapsTab = 2;

        HandAds ads;
        Day day;

        // The test economy pays 3 an ad, twice a day.
        void UseAds(string saved = null, int? today = Today)
        {
            ads = new HandAds();
            day = new Day { Today = today };
            Use(new EditorPurchaseService(), saved, null, ads, day);
        }

        static ViewConfig View => AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath).view;

        Text Named(string path) => screen.transform.Find("SafeArea/" + path).GetComponent<Text>();

        static float Top(Component part)
        {
            var corners = new Vector3[4];
            ((RectTransform)part.transform).GetWorldCorners(corners);
            return corners[1].y;
        }

        static float Bottom(Component part)
        {
            var corners = new Vector3[4];
            ((RectTransform)part.transform).GetWorldCorners(corners);
            return corners[0].y;
        }

        void PressTab(int index)
        {
            Assert.Less(index, screen.TabCount, "no such tab");
            screen.TabButton(index).onClick.Invoke();
        }

        void Tap(string id)
        {
            Assert.IsNotNull(screen.CardButton(id), "no card for " + id);
            screen.CardButton(id).onClick.Invoke();
        }

        Image Preview(string part) => screen.transform.GetComponentsInChildren<RectMask2D>().First(m => m.name == "Preview")
            .transform.Find("Figure/" + part).GetComponent<Image>();

        [Test]
        public void Tabs_ShowACardForEveryItem()
        {
            Assert.IsTrue(screen.IsOpen);
            Assert.AreEqual(ShopTab.All.Count, screen.TabCount);
            var counts = new List<int>();
            for (int i = 0; i < screen.TabCount; i++)
            {
                PressTab(i);
                counts.Add(screen.CardCount);
                foreach (ItemDef item in model.Items(ShopTab.All[i])) Assert.IsTrue(screen.CardButton(item.Id).gameObject.activeInHierarchy, item.Id);
            }
            CollectionAssert.AreEqual(new[] { 5, 5, 6, 6, 0 }, counts);
        }

        [Test]
        public void ASixthTab_WorksWithoutAnyOtherChange()
        {
            Use(new EditorPurchaseService(), null, ShopTab.All.Concat(new[] { new ShopTab(Strings.Key.Shop, ItemSlot.Cap) }).ToArray());

            Assert.AreEqual(6, screen.TabCount);
            PressTab(5);

            Assert.AreSame(model.Tabs[5], model.Tab);
            Assert.AreEqual(6, screen.CardCount);
            AssertInside();
        }

        [Test]
        public void OnTags_FollowWhatIsWorn_NotWhatIsShown()
        {
            Assert.IsTrue(screen.IsTagged("skin_tone_1"));
            Tap("skin_tone_4");
            Assert.IsFalse(screen.IsTagged("skin_tone_4"), "only tried on");
            Assert.IsTrue(screen.IsTagged("skin_tone_1"));

            screen.ActionButton.onClick.Invoke();

            Assert.IsTrue(screen.IsTagged("skin_tone_4"));
            Assert.IsFalse(screen.IsTagged("skin_tone_1"));
        }

        [Test]
        public void ATap_ChangesThePreview_AndSavesNothing()
        {
            Tap("skin_tone_4");
            Assert.AreEqual("skin_tone_4_headFront", Preview("Head").sprite.name);

            PressTab(1);
            Tap("outfit_ninja");
            Assert.AreEqual("skin_tone_4_hoodFront", Preview("Head").sprite.name, "the tone stays on under the hood");
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void PriceLine_SaysFreeYoursOrThePrice()
        {
            Use(new EditorPurchaseService(), "1|owned=skin_tone_2|worn=");

            Assert.AreEqual("Free", screen.PriceText("skin_tone_1"));
            Assert.AreEqual("Yours", screen.PriceText("skin_tone_2"));
            Assert.AreEqual("$1.99", screen.PriceText("skin_tone_3"));
        }

        [Test]
        public void TheActionButton_FollowsTheModel()
        {
            Assert.AreEqual("In use", screen.ActionText);
            Assert.IsFalse(screen.ActionButton.interactable);

            PressTab(3);
            Assert.IsFalse(screen.ActionButton.gameObject.activeSelf, "nothing is selected");

            Tap("extra_gold_chain");
            Assert.AreEqual("Buy for $1.99", screen.ActionText);
            Assert.IsTrue(screen.ActionButton.interactable);

            screen.ActionButton.onClick.Invoke();
            Assert.AreEqual("Take off", screen.ActionText);
            screen.ActionButton.onClick.Invoke();
            Assert.AreEqual("Use", screen.ActionText);
        }

        [Test]
        public void WithoutPrices_NothingCanBeBought_UntilTheyArrive()
        {
            var purchases = new EditorPurchaseService(pricesKnown: false);
            Use(purchases);
            Tap("skin_tone_4");
            Assert.IsFalse(screen.ActionButton.gameObject.activeSelf);
            Assert.AreEqual("", screen.PriceText("skin_tone_4"));

            purchases.ShowPrices();

            Assert.IsTrue(screen.ActionButton.gameObject.activeSelf);
            Assert.AreEqual("$1.99", screen.PriceText("skin_tone_4"));
        }

        [Test]
        public void APlayersBuild_ShowsNoPriceAndNoBuyButtonAnywhere()
        {
            Use(new NullPurchaseService());
            AssertHasTabs();
            for (int i = 0; i < screen.TabCount; i++)
            {
                PressTab(i);
                foreach (ItemDef item in model.Items(ShopTab.All[i]).Where(item => item.ProductId != null))
                {
                    Tap(item.Id);
                    Assert.AreEqual("", screen.PriceText(item.Id));
                    Assert.IsFalse(screen.ActionButton.gameObject.activeSelf, item.Id);
                    screen.ActionButton.onClick.Invoke();
                    screen.RestoreButton.onClick.Invoke();
                }
            }
            Assert.AreEqual(Look.Default, model.Worn);
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void TheMessage_ShowsAfterBuying_AndTimesOut()
        {
            float seconds = new ShopConfig().messageSeconds;
            PressTab(3);
            Tap("extra_gold_chain");
            Assert.AreEqual("", screen.Message);

            screen.ActionButton.onClick.Invoke();
            Assert.AreEqual("Gold chain is yours!", screen.Message);

            screen.Tick(seconds * 0.9f);
            Assert.AreEqual("Gold chain is yours!", screen.Message);
            screen.Tick(seconds * 0.2f);
            Assert.AreEqual("", screen.Message);
        }

        const int MoneyTab = 4;

        [Test]
        public void TheMoneyTab_ShowsFourPacks_WithTheirAmountsAndPrices_AndTheSmallestChosen()
        {
            Use(new EditorPurchaseService(), "1|money=cash:95");
            PressTab(MoneyTab);

            Assert.AreEqual(4, screen.PackCount);
            Assert.AreEqual(0, screen.CardCount);
            string[] ids = { "money_small", "money_medium", "money_large", "money_huge" };
            CollectionAssert.AreEqual(new[] { "$0.99", "$2.99", "$9.99", "$19.99" }, ids.Select(screen.PackPriceText));
            CollectionAssert.AreEqual(new[] { "50", "80", "300", "600" }, ids.Select(screen.PackAmountText));
            foreach (string id in ids) Assert.IsTrue(screen.PackButton(id).gameObject.activeInHierarchy, id);
            Assert.AreEqual("95", screen.BalanceText);
            Assert.AreEqual("50", screen.AmountText);
            Assert.AreEqual("For escape items only", screen.NoteText);
            Assert.AreEqual("Buy for $0.99", screen.ActionText);
            Assert.IsFalse(screen.RestoreButton.gameObject.activeSelf, "packs cannot be restored");
        }

        [Test]
        public void TappingAPack_ChoosesIt_AndBuyingPaysAndSays_WithTheBalanceFollowing()
        {
            Use(new EditorPurchaseService(), "1|money=cash:95");
            PressTab(MoneyTab);

            screen.PackButton("money_medium").onClick.Invoke();
            Assert.AreEqual("80", screen.AmountText);
            Assert.AreEqual("Buy for $2.99", screen.ActionText);

            screen.ActionButton.onClick.Invoke();

            Assert.AreEqual("You got 80!", screen.Message);
            Assert.AreEqual("175", screen.BalanceText);
            Assert.AreSame(ShopTab.Money, model.Tab);
            Assert.AreEqual("80", screen.AmountText, "the choice stays");
            Assert.AreEqual(175, model.Money);

            screen.ActionButton.onClick.Invoke();
            Assert.AreEqual("255", screen.BalanceText, "it can be bought again");
        }

        [Test]
        public void WithoutAStore_ThePacksShowNoPrice_NoButton_AndNotAvailableYet()
        {
            Use(new NullPurchaseService(), "1|money=cash:95");
            PressTab(MoneyTab);

            Assert.AreEqual(4, screen.PackCount);
            foreach (string id in new[] { "money_small", "money_huge" }) Assert.AreEqual("", screen.PackPriceText(id));
            Assert.IsFalse(screen.ActionButton.gameObject.activeSelf);
            Assert.AreEqual("Not available yet", screen.NoteText);
            screen.ActionButton.onClick.Invoke();
            Assert.AreEqual(95, model.Money);
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void APackThatDoesNotFit_HasNoButton_AndTheNoteSaysWhy()
        {
            Use(new EditorPurchaseService(), "1|money=cash:990");
            PressTab(MoneyTab);

            Assert.IsFalse(screen.ActionButton.gameObject.activeSelf);
            Assert.AreEqual("You cannot hold more money", screen.NoteText);
        }

        [Test]
        public void AnAnswerWhileTheShopWasClosed_IsToldOnce_WhenItOpens()
        {
            var answer = StoreAnswer.Waits;
            var purchases = new EditorPurchaseService(true, null, () => answer);
            Use(purchases, "1|money=cash:0");
            PressTab(MoneyTab);
            screen.ActionButton.onClick.Invoke();
            Assert.AreEqual("Waiting for approval", screen.Message);
            Assert.AreEqual("Waiting for approval", screen.NoteText);
            screen.Close();

            purchases.Approve();
            screen.Open();

            Assert.AreEqual("You got 50!", screen.Message);
            Assert.AreEqual(50, model.Money);
            screen.Tick(new ShopConfig().messageSeconds + 1f);
            Assert.AreEqual("", screen.Message);
            screen.Close();
            screen.Open();
            Assert.AreEqual("", screen.Message, "told once");
        }

        [Test]
        public void APackPaidOnAnotherTab_LeavesTheSelectionAlone()
        {
            var purchases = new EditorPurchaseService(true, null, () => StoreAnswer.Waits);
            Use(purchases, "1|money=cash:0");
            PressTab(MoneyTab);
            screen.ActionButton.onClick.Invoke();
            PressTab(3);
            Tap("extra_gold_chain");

            purchases.Approve();

            Assert.AreSame(model.Tabs[3], model.Tab);
            Assert.AreEqual("extra_gold_chain", model.Selected.Id);
            Assert.AreEqual(50, model.Money);
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        public void OnTheMoneyTab_EveryTextFitsItsBox_AndTheMessageStopsBeforeTheBalance(float width, float height)
        {
            Resize(width, height);
            Use(new EditorPurchaseService(), "1|money=cash:123456");
            PressTab(MoneyTab);
            screen.PackButton("money_huge").onClick.Invoke();
            screen.ActionButton.onClick.Invoke();
            screen.Relayout();

            foreach (Text text in screen.GetComponentsInChildren<Text>())
            {
                if (text.horizontalOverflow != HorizontalWrapMode.Overflow) continue;
                if (text.name != "Amount" && text.name != "Price" && text.name != "Balance" && text.name != "AmountName") continue;
                Assert.LessOrEqual(text.preferredWidth, text.rectTransform.rect.width + Slack, text.name + " " + text.text + " is wider than its box");
            }

            var corners = new Vector3[4];
            ((RectTransform)screen.transform.Find("SafeArea/Message")).GetWorldCorners(corners);
            float messageRight = corners[2].x;
            ((RectTransform)screen.transform.Find("SafeArea/BalanceBill")).GetWorldCorners(corners);
            Assert.LessOrEqual(messageRight, corners[0].x + Slack, "the message runs over the balance");
        }

        [Test]
        public void TheAdCard_IsAboveThePacks_AndChosen()
        {
            UseAds();
            PressTab(MoneyTab);

            Assert.IsNotNull(screen.AdButton, "no ad card");
            Assert.IsTrue(screen.AdButton.gameObject.activeInHierarchy);
            Assert.IsTrue(model.AdChosen);
            Assert.AreEqual(4, screen.PackCount);
            Assert.GreaterOrEqual(Bottom(screen.AdButton), Top(screen.PackButton("money_small")) - Slack, "the ad card is not above the packs");
            Assert.AreEqual("2 of 2 left today", screen.AdLeftText);
            Assert.AreEqual("Watch an ad", Named("ItemName").text);
            Assert.AreEqual("", screen.AmountText, "the amount of a pack is not the ad's");
            Assert.AreEqual("Paid when the ad ends", screen.NoteText);
            Assert.AreEqual(View.button, screen.AdButton.targetGraphic.color, "the frame shows the choice");

            screen.PackButton("money_small").onClick.Invoke();
            Assert.IsFalse(model.AdChosen);
            Assert.AreEqual("50", screen.AmountText);
            Assert.AreEqual("Buy for $0.99", screen.ActionText);
            Assert.AreEqual(View.wallFront, screen.AdButton.targetGraphic.color);

            screen.AdButton.onClick.Invoke();
            Assert.IsTrue(model.AdChosen);
            Assert.AreEqual("", screen.AmountText);
        }

        [Test]
        public void AnAdItem_SaysOneAd_UntilItIsYours()
        {
            UseAds();
            PressTab(CapsTab);

            Assert.AreEqual("1 ad", screen.PriceText("cap_paper"));
            Assert.AreEqual("$0.99", screen.PriceText("cap_red"));
            Assert.AreEqual(View.shop.adFace, Price("cap_paper").color);

            Tap("cap_paper");
            screen.ActionButton.onClick.Invoke();
            ads.Rewarded();
            ads.Closed();

            Assert.AreEqual("Yours", screen.PriceText("cap_paper"));
            Assert.IsTrue(screen.IsTagged("cap_paper"));
        }

        Text Price(string id) => screen.CardButton(id).transform.Find("Price").GetComponent<Text>();

        [Test]
        public void TheButton_SaysWhatTheAdGives()
        {
            UseAds();
            PressTab(MoneyTab);
            ShopConfig look = View.shop;

            Assert.AreEqual("Watch for", screen.ActionText);
            Assert.AreEqual("3", screen.ActionAmountText);
            Assert.AreEqual(look.adFace, screen.ActionButton.targetGraphic.color);
            Assert.AreEqual(look.adText, Named("Action/Label").color);
            Assert.IsTrue(screen.ActionButton.interactable);
            Assert.IsTrue(screen.ActionButton.transform.Find("Play").gameObject.activeSelf);
            Assert.IsTrue(screen.ActionButton.transform.Find("Bill").gameObject.activeSelf);

            PressTab(CapsTab);
            Tap("cap_paper");

            Assert.AreEqual("Watch 1 ad to get it", screen.ActionText);
            Assert.AreEqual("", screen.ActionAmountText);
            Assert.IsTrue(screen.ActionButton.transform.Find("Play").gameObject.activeSelf);
            Assert.IsFalse(screen.ActionButton.transform.Find("Bill").gameObject.activeSelf);

            Tap("cap_red");
            Assert.AreEqual("Buy for $0.99", screen.ActionText);
            Assert.IsFalse(screen.ActionButton.transform.Find("Play").gameObject.activeSelf);
            Assert.AreEqual(View.button, screen.ActionButton.targetGraphic.color);
        }

        [Test]
        public void TheGroupOnTheButton_StaysInsideIt_OnEverySize([Values(1080f, 1600f)] float width, [Values(1920f, 2400f)] float height)
        {
            Resize(width, height);
            UseAds();
            PressTab(MoneyTab);
            screen.Relayout();

            var corners = new Vector3[4];
            ((RectTransform)screen.ActionButton.transform).GetWorldCorners(corners);
            float left = corners[0].x;
            float right = corners[2].x;
            foreach (string part in new[] { "Play", "Bill", "Amount", "Label" })
            {
                ((RectTransform)screen.ActionButton.transform.Find(part)).GetWorldCorners(corners);
                Assert.GreaterOrEqual(corners[0].x, left - Slack, part + " leaves the button on the left");
                Assert.LessOrEqual(corners[2].x, right + Slack, part + " leaves the button on the right");
            }
            ((RectTransform)screen.ActionButton.transform.Find("Label")).GetWorldCorners(corners);
            float labelRight = corners[2].x;
            ((RectTransform)screen.ActionButton.transform.Find("Bill")).GetWorldCorners(corners);
            float billLeft = corners[0].x;
            float billRight = corners[2].x;
            Assert.LessOrEqual(labelRight, billLeft + Slack, "the words run over the bill");
            ((RectTransform)screen.ActionButton.transform.Find("Amount")).GetWorldCorners(corners);
            Assert.GreaterOrEqual(corners[0].x, billRight - Slack, "the amount is not after the bill");
            Text amount = Named("Action/Amount");
            Assert.LessOrEqual(amount.preferredWidth, amount.rectTransform.rect.width + Slack);
        }

        [Test]
        public void NoneLoaded_IsGrey_AndWakesWhenOneLoads()
        {
            UseAds();
            ads.Ready = false;
            ads.Raise();
            PressTab(MoneyTab);
            ViewConfig view = View;

            Assert.AreEqual("No ad right now", screen.ActionText);
            Assert.IsFalse(screen.ActionButton.interactable);
            Assert.AreEqual(view.wallFront, screen.ActionButton.targetGraphic.color);
            Assert.AreEqual(view.shop.muted, Named("Action/Label").color);
            Assert.IsFalse(screen.ActionButton.transform.Find("Play").gameObject.activeSelf);
            Assert.IsFalse(screen.ActionButton.transform.Find("Bill").gameObject.activeSelf);

            ads.Ready = true;
            ads.Raise();

            Assert.AreEqual("Watch for", screen.ActionText);
            Assert.IsTrue(screen.ActionButton.interactable);

            PressTab(CapsTab);
            Tap("cap_paper");
            ads.Ready = false;
            ads.Raise();
            Assert.AreEqual("No ad right now", screen.ActionText);
            Assert.IsFalse(screen.ActionButton.interactable);
        }

        [Test]
        public void AtTheLimit_ComeBackTomorrow()
        {
            UseAds("1|ads=day:5,watched:2");
            PressTab(MoneyTab);

            Assert.AreEqual("0 of 2 left today", screen.AdLeftText);
            Assert.AreEqual("Come back tomorrow", screen.ActionText);
            Assert.IsFalse(screen.ActionButton.interactable);
            Assert.AreEqual(View.wallFront, screen.ActionButton.targetGraphic.color);

            screen.ActionButton.onClick.Invoke();
            Assert.AreEqual(0, ads.Shows);
        }

        [Test]
        public void AMoneyAd_PaysAndSays_WithTheCountFollowing()
        {
            UseAds();
            PressTab(MoneyTab);

            screen.ActionButton.onClick.Invoke();
            Assert.AreEqual("No ad right now", screen.ActionText, "a second ad while one is up");
            ads.Rewarded();
            ads.Closed();

            Assert.AreEqual("You got 3!", screen.Message);
            Assert.AreEqual("3", screen.BalanceText);
            Assert.AreEqual("1 of 2 left today", screen.AdLeftText);
            Assert.AreEqual("Watch for", screen.ActionText);
        }

        [Test]
        public void ADayThatBecomesKnown_WakesTheAd()
        {
            UseAds(null, null);
            PressTab(MoneyTab);

            Assert.AreEqual("Connect to the internet first", screen.AdLeftText);
            Assert.AreEqual("No ad right now", screen.ActionText);
            Assert.IsFalse(screen.ActionButton.interactable);

            day.Today = Today;
            screen.Follow();

            Assert.AreEqual("2 of 2 left today", screen.AdLeftText);
            Assert.AreEqual("Watch for", screen.ActionText);
            Assert.IsTrue(screen.ActionButton.interactable);
        }

        [Test]
        public void WithoutAds_TheTabsLookAsBefore()
        {
            AssertHasTabs();
            var counts = new List<int>();
            for (int i = 0; i < screen.TabCount; i++)
            {
                PressTab(i);
                counts.Add(screen.CardCount);
            }
            CollectionAssert.AreEqual(new[] { 5, 5, 6, 6, 0 }, counts);
            foreach (string id in new[] { "outfit_cook", "outfit_green", "cap_paper", "cap_headband", "cap_straw", "extra_scarf", "extra_plaster", "extra_watch" })
            {
                Assert.IsTrue(Catalogue.TryGet(id, out ItemDef item), id);
                PressTab(ShopTab.All.ToList().FindIndex(t => t.Slot == item.Slot));
                Assert.IsNull(screen.CardButton(id), id + " has a card without ads");
            }

            PressTab(MoneyTab);
            Assert.IsNull(screen.AdButton);
            Assert.AreEqual(4, screen.PackCount);
            Assert.AreEqual("50", screen.AmountText);
            Assert.AreEqual("Buy for $0.99", screen.ActionText);
            Assert.AreEqual("For escape items only", screen.NoteText);
            Assert.AreNotEqual("Watch an ad", Named("ItemName").text);
        }

        [Test]
        public void WithoutAds_AnOwnedAdItem_CanBeWornAndTakenOff()
        {
            Use(new EditorPurchaseService(), "1|owned=cap_straw|worn=");
            PressTab(CapsTab);
            Assert.AreEqual(7, screen.CardCount);
            Assert.AreEqual("Yours", screen.PriceText("cap_straw"));

            screen.CardButton("cap_straw").onClick.Invoke();
            Assert.AreEqual("Use", screen.ActionText);
            screen.ActionButton.onClick.Invoke();
            Assert.IsTrue(screen.IsTagged("cap_straw"));
            Assert.AreEqual("Take off", screen.ActionText);
            screen.ActionButton.onClick.Invoke();
            Assert.IsFalse(screen.IsTagged("cap_straw"));
            Assert.AreEqual("Use", screen.ActionText);
        }

        bool Plays => Preview("FarArm").enabled == false && Preview("Chain/Piece0").gameObject.activeInHierarchy;

        [Test]
        public void TheGhorma_PlaysInThePreview_WhileHeIsSeenFromTheFront()
        {
            model.SelectTab(ItemSlot.Extra);
            Tap(Catalogue.Ghorma);
            screen.Tick(1f);
            Assert.IsTrue(Plays);
            string finger = "Chain/Piece" + (int)ChainPiece.Palm;
            Vector2 before = Preview(finger).rectTransform.anchoredPosition;
            screen.Tick(0.1f);
            Assert.AreNotEqual(before, Preview(finger).rectTransform.anchoredPosition, "it moves");

            screen.TurnRightButton.onClick.Invoke();
            Assert.IsFalse(Plays, "from the side it only hangs");
            screen.TurnLeftButton.onClick.Invoke();
            Assert.IsTrue(Plays);

            Tap(Catalogue.Ghorma);
            Assert.IsFalse(Plays);
            Assert.IsTrue(Preview("FarArm").enabled, "his own arm is back");
        }

        [Test]
        public void AWornGhorma_PlaysAgain_AfterANewModelIsBound()
        {
            const string saved = "1|owned=" + Catalogue.Ghorma + "|worn=" + Catalogue.Ghorma;
            for (int i = 0; i < 2; i++)
            {
                Use(new EditorPurchaseService(), saved);
                Assert.IsTrue(Plays, "bound " + (i + 1) + " times");
            }
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1600f, 2560f)]
        public void NineCards_StayInside_OnAShortScreen(float width, float height)
        {
            Resize(width, height);
            UseAds();
            AssertHasTabs();
            var counts = new List<int>();
            for (int i = 0; i < screen.TabCount - 1; i++)
            {
                PressTab(i);
                screen.Relayout();
                counts.Add(screen.CardCount);
                AssertCardsFit();
            }
            CollectionAssert.AreEqual(new[] { 5, 7, 9, 9 }, counts);
        }

        void AssertCardsFit()
        {
            Button[] cards = model.Items(model.Tab).Select(item => screen.CardButton(item.Id)).ToArray();
            float nameTop = Top(Named("ItemName"));
            var corners = new Vector3[4];
            for (int i = 0; i < cards.Length; i++)
            {
                Assert.GreaterOrEqual(Bottom(cards[i]), nameTop - Slack, cards[i].name + " runs into the item's name");
                for (int j = i + 1; j < cards.Length; j++) Assert.IsFalse(Overlap(cards[i], cards[j]), cards[i].name + " and " + cards[j].name + " overlap");
                ((RectTransform)cards[i].transform).GetWorldCorners(corners);
                float left = corners[0].x;
                float right = corners[2].x;
                foreach (string part in new[] { "Name", "Price" })
                {
                    Text text = cards[i].transform.Find(part).GetComponent<Text>();
                    var box = new Vector3[4];
                    text.rectTransform.GetWorldCorners(box);
                    Assert.GreaterOrEqual(box[0].x, left - Slack, part + " of " + cards[i].name + " leaves its card");
                    Assert.LessOrEqual(box[2].x, right + Slack, part + " of " + cards[i].name + " leaves its card");
                    Assert.LessOrEqual(text.preferredWidth, text.rectTransform.rect.width + Slack, part + " " + text.text + " of " + cards[i].name + " is cut off");
                }
            }
        }

        static bool Overlap(Button a, Button b)
        {
            var one = new Vector3[4];
            var two = new Vector3[4];
            ((RectTransform)a.transform).GetWorldCorners(one);
            ((RectTransform)b.transform).GetWorldCorners(two);
            return one[0].x < two[2].x - Slack && two[0].x < one[2].x - Slack && one[0].y < two[1].y - Slack && two[0].y < one[1].y - Slack;
        }

        [Test]
        public void Back_ClosesOnce_AndDropsTryOns()
        {
            int closed = 0;
            screen.Closed += () => closed++;
            Tap("skin_tone_4");

            screen.BackButton.onClick.Invoke();

            Assert.AreEqual(1, closed);
            Assert.IsFalse(screen.IsOpen);
            Assert.AreEqual(Look.Default, model.Shown);

            screen.Open();
            Assert.AreEqual("skin_tone_1_headFront", Preview("Head").sprite.name);
        }

        [Test]
        public void Arrows_TurnHimThroughAllFourSides()
        {
            var seen = new List<Facing4> { screen.Facing };
            for (int i = 0; i < 4; i++)
            {
                screen.TurnRightButton.onClick.Invoke();
                seen.Add(screen.Facing);
            }
            CollectionAssert.AreEqual(new[] { Facing4.Front, Facing4.Left, Facing4.Back, Facing4.Right, Facing4.Front }, seen);

            screen.TurnLeftButton.onClick.Invoke();
            Assert.AreEqual(Facing4.Right, screen.Facing);
            Assert.AreEqual("skin_tone_1_headSide", Preview("Head").sprite.name);
            Assert.AreEqual(-1f, Preview("Head").rectTransform.localScale.x, 1e-3f);
        }

        void AssertInside()
        {
            var area = (RectTransform)screen.GetComponentInChildren<SafeAreaFitter>(true).transform;
            Rect inside = area.rect;
            var corners = new Vector3[4];
            foreach (Button button in screen.GetComponentsInChildren<Button>())
            {
                Assert.IsTrue(button.transform.IsChildOf(area), button.name + " ignores the safe area");
                ((RectTransform)button.transform).GetWorldCorners(corners);
                foreach (Vector3 corner in corners)
                {
                    Vector3 p = area.InverseTransformPoint(corner);
                    Assert.IsTrue(p.x >= inside.xMin - Slack && p.x <= inside.xMax + Slack && p.y >= inside.yMin - Slack && p.y <= inside.yMax + Slack,
                        button.name + " leaves the safe area");
                }
            }
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1600f, 2560f)]
        public void EverythingToTap_SitsInsideTheSafeArea(float width, float height)
        {
            Resize(width, height);
            screen.Relayout();
            AssertHasTabs();
            for (int i = 0; i < screen.TabCount; i++)
            {
                PressTab(i);
                Assert.GreaterOrEqual(screen.GetComponentsInChildren<Button>().Length, 5 + screen.CardCount);
                AssertInside();
            }
        }

        [Test]
        public void Touches_StopAtTheShopsOwnBackground()
        {
            Transform first = screen.transform.GetChild(0);
            var background = first.GetComponent<Image>();
            var rect = (RectTransform)first;

            Assert.IsTrue(background.raycastTarget, "a touch would reach the panel behind");
            Assert.AreEqual(1f, background.color.a);
            Assert.AreEqual(((RectTransform)screen.transform).rect.size, rect.rect.size);
        }

        [Test]
        public void EveryWord_ComesFromTheStringsTable()
        {
            AssertHasTabs();
            for (int i = 0; i < screen.TabCount; i++)
            {
                PressTab(i);
                foreach (Text text in screen.GetComponentsInChildren<Text>()) Assert.IsFalse(text.text.Contains("_"), "a key shows: " + text.text);
            }
        }

        [Test]
        public void ThePrivacyLine_TakesRestoresPlaceOnTheMoneyTab_OnlyWhereRequired()
        {
            UseAds();
            PressTab(MoneyTab);
            Assert.IsFalse(screen.PrivacyButton.gameObject.activeSelf);

            ads.Privacy = true;
            ads.Raise();
            Assert.IsTrue(screen.PrivacyButton.gameObject.activeSelf);
            Assert.IsFalse(screen.RestoreButton.gameObject.activeSelf);
            Assert.AreEqual("Ad privacy choices", Named("PrivacyLabel").text);
            screen.PrivacyButton.onClick.Invoke();
            Assert.AreEqual(1, ads.PrivacyShows);

            PressTab(CapsTab);
            Assert.IsFalse(screen.PrivacyButton.gameObject.activeSelf);
            Assert.IsTrue(screen.RestoreButton.gameObject.activeSelf);
        }
    }
}
