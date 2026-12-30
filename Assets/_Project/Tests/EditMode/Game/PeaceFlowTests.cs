using System.Reflection;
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
    // An angry prisoner through the real scene and controller; every way out ends on his feet.
    public class PeaceFlowTests : InputTestFixture
    {
        const float HomeTick = 0.05f;
        const float Never = 100000f;
        const float Arrived = 0.08f;
        const float WalkPush = 0.5f;
        const int MaxTicks = 4000;
        const int Nico = 1;
        const string Angry = "1|money=cash:100|trust=told:524287,nico:0";
        const string AngryWithHisRadio = Angry + "|help=who:nico,what:radio,where:level01,pay:40,found:1";

        GameController controller;
        HomeController home;
        MemoryWardrobeStore store;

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

        void Boot(string saved)
        {
            store = new MemoryWardrobeStore { Text = saved };
            ShopServices.Override = () => new ShopServices(store, new EditorPurchaseService(), null);
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            controller = Object.FindAnyObjectByType<GameController>();
            var canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1080f, 2400f);
            controller.UseFixedScreen(1080, 2400);
            controller.Boot();
            home = controller.Home;
            controller.GoHome();
            Quiet();
        }

        // A prison where nobody asks by himself, with the levels a player could have.
        void Quiet()
        {
            var serialized = new SerializedObject(home);
            var config = Object.Instantiate(AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath));
            config.prison.firstLetterSeconds = Never;
            config.prison.letterMinSeconds = Never;
            config.prison.letterMaxSeconds = Never;
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            home.Bind(controller.Save, new UnknownDay(), 1, new LevelList(new[] { LevelOne.Def(), LaterLevels.Two() }, controller.Save, 3));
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

        // Across the corridor and up to him; true once one of his screens has opened.
        bool GoTo(int room)
        {
            Assert.IsTrue(WalkTo(home.Sim.Map.Door(0)), "the way to the corridor");
            WalkTo(home.Sim.Map.Spot(room));
            return home.Blocked;
        }

        void Rest(int ticks)
        {
            for (int i = 0; i < ticks; i++) controller.HomeAdvance(Vec2.Zero, HomeTick);
        }

        void OpenPeace(string saved = Angry)
        {
            Boot(saved);
            Assert.IsTrue(GoTo(Nico));
            Assert.IsTrue(home.Peace.IsOpen);
        }

        int Trust => controller.Save.Trust.Of(Nico);

        int Price => controller.Save.Economy.relations.peacePrice;

        void AssertAtHisDoor()
        {
            Assert.IsFalse(home.Blocked);
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);
            Assert.AreEqual(home.Sim.Map.Door(Nico).X, home.Sim.PlayerPosition.X, 0.01f);
        }

        void CloseAndReopen()
        {
            home.Close();
            Assert.IsFalse(home.Peace.IsOpen);
            Assert.IsFalse(home.Blocked);
            home.Open();
            Rest(5);
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);
            Assert.IsFalse(home.Blocked);
            Assert.IsTrue(home.CanLeave);
        }

        [Test]
        public void AnAngryPrisoner_OpensThePeaceScreen()
        {
            Boot(Angry);
            store.Saves = 0;

            Assert.IsTrue(GoTo(Nico));

            Assert.IsTrue(home.Peace.IsOpen);
            Assert.AreEqual(PrisonState.Unwelcome, home.Sim.State);
            Assert.AreEqual(Strings.Get(Strings.Key.CellOf, Roster.Name(Nico)), home.Peace.TitleText);
            Assert.AreEqual(0, store.Saves);
        }

        [Test]
        public void AGift_CostsThePrice_OneWrite_AndHeStays()
        {
            OpenPeace();
            Vec2 stood = home.Sim.PlayerPosition;
            store.Saves = 0;

            home.Peace.GiftButton.onClick.Invoke();

            Assert.AreEqual(100 - Price, controller.Save.Money);
            Assert.AreEqual(MoneyText.Of(100 - Price), home.Screen.BalanceText);
            Assert.AreEqual(1, Trust);
            Assert.AreEqual(1, store.Saves, "the money and the trust are one write, made before anything moves");
            home.Peace.GiftButton.onClick.Invoke();
            Assert.AreEqual(1, store.Saves, "a second tap buys nothing");
            Assert.IsTrue(home.Peace.IsOpen);

            home.Peace.Step(GivePlay.End);

            Assert.IsFalse(home.Blocked);
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);
            Assert.AreEqual(1, home.Screen.Marks(Nico).Lit);
            Assert.IsTrue(home.Screen.PopShown(Nico));
            Assert.AreEqual(Strings.Get(Strings.Key.TrustUp), home.Screen.PopText(Nico));
            Rest(20);
            Assert.AreEqual(stood.X, home.Sim.PlayerPosition.X, 0.01f, "he may stay");
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);
        }

        [Test]
        public void Leaving_ThrowsHimToTheDoor()
        {
            OpenPeace();
            store.Saves = 0;

            home.Peace.BackButton.onClick.Invoke();
            Assert.IsTrue(home.Blocked, "first he flies");
            home.Peace.Step(ThrowPlay.End);

            AssertAtHisDoor();
            Assert.AreEqual((0, 100, 0), (Trust, controller.Save.Money, store.Saves));
            WalkTo(home.Sim.Map.Spot(Nico));
            Assert.IsTrue(home.Peace.IsOpen, "he can try again");
            Assert.IsFalse(home.Peace.Throwing);
        }

        // A frame of the screen itself, which reads the keyboard; its clock is stepped by hand.
        void PressBackKey(Keyboard keyboard)
        {
            Press(keyboard.escapeKey);
            typeof(TalkScreen).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(home.Peace, null);
            Release(keyboard.escapeKey);
        }

        [Test]
        public void TheBackKey_StartsTheThrowOnce_AndCannotCutItShort()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            OpenPeace();

            PressBackKey(keyboard);
            Assert.IsTrue(home.Peace.Throwing);
            home.Peace.Step(ThrowPlay.End / 2f);

            PressBackKey(keyboard);
            Assert.IsTrue(home.Peace.IsOpen);
            Assert.IsTrue(home.Peace.Throwing);
            home.Peace.Step(ThrowPlay.End / 2f);
            AssertAtHisDoor();
        }

        [Test]
        public void AFreeJob_PaysNothing_AndMakesTrustOne()
        {
            OpenPeace();

            home.Peace.WorkButton.onClick.Invoke();

            Assert.IsFalse(home.Peace.IsOpen);
            Assert.AreEqual(controller.Save.Economy.relations.peaceJob, home.Job.Job);
            Assert.AreEqual(Strings.Get(Strings.Key.JobFree), home.Job.PayText);
            JobHands.PlayAll(home.Job);
            Assert.AreEqual(Strings.Get(Strings.Key.JobForgiven, Roster.Name(Nico)), home.Job.CountText);
            Assert.AreEqual((1, 100), (Trust, controller.Save.Money));

            home.Job.OkButton.onClick.Invoke();
            Rest(10);

            Assert.IsFalse(home.Blocked);
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);
            Assert.IsTrue(home.Screen.PopShown(Nico));
        }

        [Test]
        public void AFreeJobGivenUp_IsThrownOut()
        {
            OpenPeace();
            home.Peace.WorkButton.onClick.Invoke();

            home.Job.BackButton.onClick.Invoke();

            Assert.IsNull(home.Job);
            Assert.IsTrue(home.Peace.Throwing);
            home.Peace.Step(ThrowPlay.End);
            AssertAtHisDoor();
            Assert.AreEqual((0, 100), (Trust, controller.Save.Money));
        }

        [Test]
        public void TimeUp_TryAgain_IsStillFree()
        {
            OpenPeace();
            // The shipped free job has no clock, so this one is another.
            controller.Save.Economy.relations.peaceJob = JobCatalogue.Dishes;
            home.Peace.WorkButton.onClick.Invoke();
            home.Job.Step(home.Task.ClockSeconds);
            Assert.IsTrue(home.Task.TimeUp);

            home.Job.OkButton.onClick.Invoke();

            Assert.IsFalse(home.Task.TimeUp);
            Assert.AreEqual(Strings.Get(Strings.Key.JobFree), home.Job.PayText);
            JobHands.PlayAll(home.Job);
            Assert.AreEqual(Strings.Get(Strings.Key.JobForgiven, Roster.Name(Nico)), home.Job.CountText);
            Assert.AreEqual((1, 100), (Trust, controller.Save.Money));
        }

        [Test]
        public void AJobFromTheList_AfterAFreeOneGivenUp_PaysAgain()
        {
            OpenPeace();
            string job = controller.Save.Economy.relations.peaceJob;
            home.Peace.WorkButton.onClick.Invoke();
            home.Job.BackButton.onClick.Invoke();
            home.Peace.Step(ThrowPlay.End);

            home.Screen.JobsButton.onClick.Invoke();
            home.Jobs.WorkButton(job).onClick.Invoke();
            Assert.AreEqual(MoneyText.Gain(controller.Save.JobPay(job)), home.Job.PayText);
            home.Job.BackButton.onClick.Invoke();

            Assert.IsFalse(home.Peace.IsOpen, "nobody throws him out of his own cell");
            Assert.IsTrue(home.Jobs.IsOpen);
        }

        [TestCase(0f)]
        [TestCase(1.3f)]
        public void HomeClosedMidThrow_Reopens_Walking(float at)
        {
            OpenPeace();
            home.Peace.BackButton.onClick.Invoke();
            home.Peace.Step(at);

            CloseAndReopen();

            Assert.AreEqual((0, 100), (Trust, controller.Save.Money));
        }

        [Test]
        public void HomeClosedOnTheOpenScreen_Reopens_Walking()
        {
            OpenPeace();
            CloseAndReopen();
            Assert.AreEqual((0, 100), (Trust, controller.Save.Money));
        }

        [Test]
        public void HomeClosedMidGift_KeepsThePeace()
        {
            OpenPeace();
            home.Peace.GiftButton.onClick.Invoke();
            home.Peace.Step(0.5f);

            CloseAndReopen();

            Assert.AreEqual((1, 100 - Price), (Trust, controller.Save.Money));
            Assert.AreEqual(1, home.Screen.Marks(Nico).Lit);
            Assert.IsFalse(GoTo(Nico), "he lets the player in");
        }

        [Test]
        public void HomeClosedInTheFreeJob_LeavesHimAngry()
        {
            OpenPeace();
            home.Peace.WorkButton.onClick.Invoke();
            JobHands.Play(home.Job);

            CloseAndReopen();

            Assert.IsNull(home.Job);
            Assert.AreEqual((0, 100), (Trust, controller.Save.Money));
            Assert.IsTrue(GoTo(Nico));
            Assert.IsTrue(home.Peace.IsOpen);
        }

        [Test]
        public void HomeClosedInTheThrowAfterAFreeJob_Reopens_Walking()
        {
            OpenPeace();
            home.Peace.WorkButton.onClick.Invoke();
            home.Job.BackButton.onClick.Invoke();
            home.Peace.Step(1f);

            CloseAndReopen();

            Assert.AreEqual((0, 100), (Trust, controller.Save.Money));
        }

        [Test]
        public void BringingHisThing_StillWorksWhileAngry()
        {
            Boot(AngryWithHisRadio);

            Assert.IsTrue(GoTo(Nico));

            Assert.IsFalse(home.Peace.IsOpen);
            Assert.IsTrue(home.Outcome.IsOpen);
            Assert.AreEqual((1, 140), (Trust, controller.Save.Money));
        }

        [Test]
        public void WhatHeWears_ShowsOnThePeaceScreen()
        {
            OpenPeace();
            Assert.IsTrue(Catalogue.TryGet("outfit_ninja", out ItemDef ninja));
            home.Wear(Look.Default.With(ninja));
            StringAssert.StartsWith("outfit_ninja", TalkChecks.Named(home.Peace, "Player").Find("Torso").GetComponent<Image>().sprite.name);
        }
    }
}
