using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    // A day without snitches, asked for through the real scene; Slick is the angry one, and Nico stands in for Sam, whose cell is no short walk.
    public class ProtectionFlowTests : InputTestFixture
    {
        const float HomeTick = 0.05f;
        const float Never = 100000f;
        const float Arrived = 0.08f;
        const float WalkPush = 0.5f;
        const float Later = 1f;
        const int MaxTicks = 4000;
        const int SnitchTicks = 1200;
        const int Frames = 100;
        const int Nico = 1;
        const int Slick = 3;
        const int Day = 100;
        const string SlickIsAngry = "1|money=cash:100|trust=told:524287,slick:0";
        const string Quiet = "Nico keeps them quiet for now";
        const string Angry = "Slick is angry. Go to his cell and make peace";

        GameController controller;
        HomeController home;
        MemoryWardrobeStore store;
        SettableDay days;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Touchscreen>();
        }

        public override void TearDown()
        {
            ShopServices.Override = null;
            GameController.SeedOverride = null;
            base.TearDown();
        }

        void Boot(string saved = SlickIsAngry, int? today = Day)
        {
            store = new MemoryWardrobeStore { Text = saved };
            days = new SettableDay { Today = today };
            ShopServices.Override = () => new ShopServices(store, new EditorPurchaseService(), days);
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            controller = Object.FindAnyObjectByType<GameController>();
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1080f, 2400f);
            controller.UseFixedScreen(1080, 2400);
            controller.Boot();
            controller.Save.Economy.relations.protection.id = Roster.Ids[Nico];
            home = controller.Home;
            controller.GoHome();
            AskNobody();
        }

        // A prison where nobody asks by himself.
        void AskNobody()
        {
            var serialized = new SerializedObject(home);
            var config = Object.Instantiate(AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath));
            config.prison.firstLetterSeconds = Never;
            config.prison.letterMinSeconds = Never;
            config.prison.letterMaxSeconds = Never;
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            home.Bind(controller.Save, days, 1, controller.ListFor(controller.Save));
            home.Open();
        }

        bool WalkTo(Vec2 to)
        {
            for (int i = 0; i < MaxTicks; i++)
            {
                PrisonSim sim = home.Sim;
                if (sim.State != PrisonState.Walking) return false;
                Vec2 way = to - sim.PlayerPosition;
                if (way.Length <= Arrived) return true;
                controller.HomeAdvance(way * (WalkPush / way.Length), HomeTick);
            }
            return false;
        }

        void Rest(int ticks)
        {
            for (int i = 0; i < ticks; i++) controller.HomeAdvance(Vec2.Zero, HomeTick);
        }

        void GoToNico()
        {
            Assert.IsTrue(WalkTo(home.Sim.Map.Door(0)), "the way to the corridor");
            WalkTo(home.Sim.Map.Spot(Nico));
        }

        void Ask(string saved = SlickIsAngry, int? today = Day)
        {
            Boot(saved, today);
            Assert.IsTrue(home.Sim.Letters.Ask(Nico, LetterKind.Protection));
            GoToNico();
            Assert.AreEqual((PrisonState.AtPrisoner, true), (home.Sim.State, home.Friend.IsOpen));
            home.Friend.Step(Later);
            store.Saves = 0;
        }

        void Press(Button button)
        {
            Assert.IsTrue(button.gameObject.activeInHierarchy, button.name);
            button.onClick.Invoke();
        }

        void PressOk()
        {
            home.Friend.Step(Later);
            Press(home.Friend.OkButton);
        }

        int Trust => controller.Save.Trust.Of(Nico);

        int Money => controller.Save.Money;

        void AssertOver(bool asks)
        {
            Assert.IsFalse(home.Blocked);
            Assert.AreEqual((PrisonState.Walking, asks), (home.Sim.State, home.Sim.Letters.Open(Nico)));
        }

        void AssertQuiet(bool quiet)
        {
            Assert.AreEqual((quiet, quiet), (controller.Save.Protected, home.Screen.ShieldShown));
            Assert.AreEqual(quiet ? Quiet : Angry, home.Screen.HintText);
        }

        [Test]
        public void Paying_KeepsThemQuiet_AndShowsTheShield()
        {
            Ask();
            AssertQuiet(false);
            Assert.AreEqual(Strings.Get(Strings.Key.ProtectionAsk), home.Friend.SpeechText);

            Press(home.Friend.PayButton);

            Assert.AreEqual((80, 2, 1), (Money, Trust, store.Saves));
            Assert.AreEqual(("80", "80"), (home.Friend.BalanceText, home.Screen.BalanceText));
            Assert.AreEqual(Strings.Get(Strings.Key.ProtectionYes), home.Friend.SpeechText);
            AssertQuiet(true);
            home.Friend.OkButton.onClick.Invoke();
            Assert.IsTrue(home.Friend.IsOpen, "a double tap on Pay does not close what he says");
            PressOk();
            AssertOver(asks: false);
            Assert.AreEqual((80, 1), (Money, store.Saves));
        }

        [Test]
        public void WhileProtected_NobodyTellsTheGuard()
        {
            Ask();
            Press(home.Friend.PayButton);
            PressOk();
            Assert.IsTrue(WalkTo(home.Sim.Map.Door(0)));
            for (int i = 0; i < SnitchTicks; i++)
            {
                controller.HomeAdvance(Vec2.Zero, HomeTick);
                Assert.AreEqual(-1, home.Sim.SnitchRoom);
            }

            days.Today++;
            bool told = false;
            for (int i = 0; i < SnitchTicks && !told; i++)
            {
                controller.HomeAdvance(Vec2.Zero, HomeTick);
                told = home.Sim.SnitchRoom == Slick;
            }
            Assert.IsTrue(told, "the next day he tells again");
        }

        [Test]
        public void Working_PaysNothing_AndProtects()
        {
            Ask();
            Press(home.Friend.WorkButton);
            Assert.IsFalse(home.Friend.IsOpen);
            Assert.AreEqual((controller.Save.Economy.relations.peaceJob, "Free"), (home.Job.Job, home.Job.PayText));
            AssertQuiet(false);

            JobHands.PlayAll(home.Job);

            Assert.AreEqual("Done! Nico keeps them quiet for now.", home.Job.CountText);
            Assert.AreEqual((100, 3, 1), (Money, Trust, store.Saves));
            AssertQuiet(true);
            home.Job.OkButton.onClick.Invoke();
            AssertOver(asks: false);
            Assert.IsTrue(home.Screen.PopShown(Nico));
        }

        [Test]
        public void GivingUpTheWork_LeavesHimAsking()
        {
            Ask();
            Press(home.Friend.WorkButton);
            home.Job.BackButton.onClick.Invoke();

            Assert.IsNull(home.Job);
            AssertOver(asks: true);
            AssertQuiet(false);
            Assert.AreEqual((100, 2, 0), (Money, Trust, store.Saves));

            home.Screen.JobsButton.onClick.Invoke();
            string job = controller.Save.Economy.relations.peaceJob;
            home.Jobs.WorkButton(job).onClick.Invoke();
            Assert.AreEqual(MoneyText.Gain(controller.Save.JobPay(job)), home.Job.PayText, "a job from the list pays as always");
        }

        [Test]
        public void ANo_CostsOneTrust_AndHeStopsAsking()
        {
            Ask();
            Press(home.Friend.NoButton);

            AssertOver(asks: false);
            AssertQuiet(false);
            Assert.AreEqual((100, 1), (Money, Trust));
            Assert.AreEqual("-1 trust", home.Screen.PopText(Nico));
            Assert.IsFalse(home.Sim.Letters.Ask(Nico, LetterKind.Protection), "not before the next win");
        }

        [Test]
        public void Back_ChangesNothing()
        {
            Ask();
            home.Friend.BackButton.onClick.Invoke();
            AssertOver(asks: true);
            AssertQuiet(false);
            Assert.AreEqual((100, 2, 0), (Money, Trust, store.Saves));
        }

        [Test]
        public void TooPoor_PayDoesNothing_ButWorkDoes()
        {
            Ask("1|money=cash:19|trust=told:524287,slick:0");
            Assert.IsFalse(home.Friend.PayButton.interactable);
            home.Friend.PayButton.onClick.Invoke();
            Assert.AreEqual((19, 0), (Money, store.Saves));
            AssertQuiet(false);
            Press(home.Friend.WorkButton);
            Assert.IsNotNull(home.Job);
        }

        [Test]
        public void APeaceMadeMeanwhile_MakesItAJob()
        {
            Boot();
            Assert.IsTrue(home.Sim.Letters.Ask(Nico, LetterKind.Protection));
            Assert.IsTrue(controller.Save.MakePeace(Slick));
            GoToNico();
            Assert.IsFalse(home.Friend.IsOpen);
            Assert.IsNotNull(home.Job);
            Assert.AreEqual(MoneyText.Gain(controller.Save.JobPay(home.Job.Job, Nico)), home.Job.PayText);
        }

        [Test]
        public void TheNextDay_TakesTheShieldAway()
        {
            Ask();
            Press(home.Friend.PayButton);
            PressOk();
            Rest(5);
            AssertQuiet(true);
            days.Today++;
            Rest(1);
            AssertQuiet(false);
            StringAssert.DoesNotContain("guard", store.Text);
        }

        [Test]
        public void BoughtWithoutInternet_ItLastsThroughTheDayThatBecomesKnown()
        {
            Ask(today: null);
            Press(home.Friend.PayButton);
            PressOk();
            Rest(5);
            AssertQuiet(true);
            days.Today = Day;
            Rest(1);
            AssertQuiet(true);
            StringAssert.Contains("guard:" + Day, store.Text);
            days.Today++;
            Rest(1);
            AssertQuiet(false);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void HomeClosedWhileHeAsks_KeepsHisBubble_UnlessItIsPaid(bool paid)
        {
            Ask();
            if (paid) Press(home.Friend.PayButton);
            home.Close();
            Assert.IsFalse(home.Friend.IsOpen || home.Blocked);
            home.Open();
            AssertOver(asks: !paid);
            AssertQuiet(paid);
        }

        [Test]
        public void HomeClosedInTheWork_LeavesHimAsking()
        {
            Ask();
            Press(home.Friend.WorkButton);
            home.Close();
            home.Open();
            Assert.IsNull(home.Job);
            AssertOver(asks: true);
            AssertQuiet(false);
        }

        [Test]
        public void AHomeFrameWithTheShield_DoesNotAllocate()
        {
            Ask();
            Press(home.Friend.PayButton);
            PressOk();
            Rest(5);
            Assert.AreEqual(0L, Allocations.During(() =>
            {
                for (int i = 0; i < Frames; i++) controller.HomeAdvance(Vec2.Zero, HomeTick);
            }));
            Assert.IsTrue(home.Screen.ShieldShown);
        }

        sealed class SettableDay : IDaySource
        {
            public int? Today { get; set; }
        }
    }
}
