using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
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
    // The prison home through the real scene and controller; input is a test device and time is the test's own.
    public class HomeFlowTests : InputTestFixture
    {
        const ulong Seed = 7;
        const float Tick = 1f / 60f;
        const float HomeTick = 0.05f;
        const int MaxTicks = 4000;
        const int PanelTicks = 120;
        const int Frames = 100;
        const int SeedsToTry = 200;
        const float Arrived = 0.08f;
        const float WalkPush = 0.5f;
        const float Eps = 1e-3f;
        const string Untold = "1|money=cash:40";
        const string Start = "1|money=cash:40|trust=told:524287";
        const string MovedTrust = "1|money=cash:40|trust=done:6,nico:3,rookie:2,doc:2,red:1,sam:3,chef:0,ed:3";

        static IEnumerable<string> ReadyJobs => JobCatalogue.Ready;

        GameController controller;
        HomeController home;
        MemoryWardrobeStore store;
        Touchscreen screen;

        public override void Setup()
        {
            base.Setup();
            screen = InputSystem.AddDevice<Touchscreen>();
            Boot(Start);
        }

        public override void TearDown()
        {
            ShopServices.Override = null;
            GameController.SeedOverride = null;
            base.TearDown();
        }

        void Boot(string saved, IDaySource days = null)
        {
            store = new MemoryWardrobeStore { Text = saved };
            ShopServices.Override = () => new ShopServices(store, new EditorPurchaseService(), days);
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
        }

        // Every request comes within a blink, so the first of them can be waited for.
        void AskQuickly(int seed)
        {
            var serialized = new SerializedObject(home);
            var config = Object.Instantiate(AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath));
            config.prison.firstLetterSeconds = 0.05f;
            config.prison.letterMinSeconds = 0.05f;
            config.prison.letterMaxSeconds = 0.05f;
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            home.Bind(controller.Save, new UnknownDay(), (ulong)seed, controller.ListFor(controller.Save));
            home.Open();
        }

        void Rest(float seconds)
        {
            for (float t = 0f; t < seconds; t += HomeTick) controller.HomeAdvance(Vec2.Zero, HomeTick);
        }

        // Straight at the point, one stick push at a time, so the test needs no thumb.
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

        // Until the first request lies across the corridor from his own cell, then stands in front of it; false when nobody asks.
        bool GoToAPrisoner(out int room, string job = JobCatalogue.Laundry)
        {
            for (int seed = 1; seed < SeedsToTry; seed++)
            {
                AskQuickly(seed);
                Rest(0.2f);
                room = 1;
                if (!home.Sim.Letters.Open(room)) continue;
                home.Sim.Letters.Ask(room, LetterKind.Job, job: job);
                Assert.IsTrue(WalkTo(home.Sim.Map.Door(0)), "the way to the corridor");
                WalkTo(home.Sim.Map.Spot(room));
                return home.Sim.State == PrisonState.AtPrisoner;
            }
            room = 0;
            return false;
        }

        // Stands in the corridor until the guard comes by.
        void BeSeen()
        {
            Assert.IsTrue(WalkTo(new Vec2(home.Sim.Map.CorridorX, home.Sim.Map.Door(0).Y)));
            for (int i = 0; i < MaxTicks && home.Sim.State == PrisonState.Walking; i++) controller.HomeAdvance(Vec2.Zero, HomeTick);
            Assert.AreEqual(PrisonState.Seen, home.Sim.State);
        }

        void SortEverything()
        {
            LaundryScreen laundry = home.Laundry;
            LaundrySort sort = home.Sort;
            LaundryLayout layout = laundry.Layout;
            while (!sort.Done)
            {
                Box piece = layout.Piece(0);
                Box basket = layout.Basket((int)sort.KindOf(sort.At(0)));
                Assert.IsTrue(laundry.Grab(new Vector2(piece.X + piece.W / 2f, piece.Y + piece.H / 2f)));
                laundry.Release(new Vector2(basket.X + basket.W / 2f, basket.Y + basket.H / 2f));
            }
        }

        static void Update(Component screenOrController)
        {
            MethodInfo update = screenOrController.GetType().GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance);
            update.Invoke(screenOrController, null);
        }

        [Test]
        public void Home_ShowsNoLevel_AndALevelShowsNoHome()
        {
            Assert.IsTrue(home.IsOpen);
            Assert.IsNull(controller.Sim, "no level has started");
            Assert.IsNull(controller.Level);
            Assert.IsFalse(Object.FindAnyObjectByType<LevelView>(FindObjectsInactive.Include).gameObject.activeSelf);
            Assert.IsFalse(Object.FindAnyObjectByType<ActorLayer>(FindObjectsInactive.Include).gameObject.activeSelf);
            Assert.IsFalse(controller.KitHud.gameObject.activeSelf);
            Assert.IsTrue(home.Screen.IsOpen);
            Assert.IsTrue(home.View.gameObject.activeSelf);

            controller.StartAttempt(Seed);

            Assert.IsFalse(home.IsOpen);
            Assert.IsFalse(home.Screen.IsOpen);
            Assert.IsFalse(home.View.gameObject.activeSelf);
            Assert.IsTrue(Object.FindAnyObjectByType<LevelView>(FindObjectsInactive.Include).gameObject.activeSelf);
            Assert.IsTrue(Object.FindAnyObjectByType<ActorLayer>(FindObjectsInactive.Include).gameObject.activeSelf);
            Assert.IsTrue(controller.KitHud.gameObject.activeSelf);
        }

        [Test]
        public void Escape_OpensTheList_AndPlayStartsLevelOne_WithTheSeedsLevel()
        {
            GameController.SeedOverride = Seed;

            home.Screen.EscapeButton.onClick.Invoke();
            Assert.IsTrue(home.Levels.IsOpen, "the level list opens first");
            Assert.IsNull(controller.Sim);
            home.Levels.PlayButton(0).onClick.Invoke();

            Assert.IsFalse(home.IsOpen);
            GeneratedLevel started = controller.Level;
            Vec2 guard = controller.Sim.Officers[0].Pose.Position;
            int guards = controller.Sim.Officers.Count;

            controller.StartAttempt(Seed);

            Assert.AreEqual(controller.Level.Seed, started.Seed);
            Assert.AreEqual(Seed, started.Seed);
            Assert.AreEqual(guards, controller.Sim.Officers.Count);
            Assert.AreEqual(guard.X, controller.Sim.Officers[0].Pose.Position.X, Eps);
            Assert.AreEqual(guard.Y, controller.Sim.Officers[0].Pose.Position.Y, Eps);
        }

        [Test]
        public void BackToThePrison_FromTheLostPanel_AndFromAWin()
        {
            controller.StartAttempt(Seed, 1);
            controller.Sim.Officers[0].RaiseAlert(controller.Sim.PlayerPosition);
            for (int i = 0; i < MaxTicks && !controller.Hud.CaughtPanel.activeSelf; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.IsTrue(controller.Hud.CaughtPanel.activeSelf);
            StealthSim lost = controller.Sim;

            controller.Hud.CaughtBackButton.onClick.Invoke();

            Assert.IsTrue(home.IsOpen);
            Assert.IsFalse(controller.Hud.CaughtPanel.activeSelf);
            Assert.IsNull(controller.Sim);

            controller.StartAttempt(Seed);
            Assert.IsTrue(ScriptedWalk.WalkTo(controller, controller.Level.Map.Exits[0], MaxTicks, Tick));
            for (int i = 0; i < PanelTicks && !controller.Escaped.IsOpen; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.IsTrue(controller.Escaped.IsOpen);

            controller.Escaped.BackButton.onClick.Invoke();

            Assert.IsTrue(home.IsOpen);
            Assert.IsFalse(controller.Escaped.IsOpen);
            Assert.AreNotSame(lost, controller.Sim);
        }

        [Test]
        public void TheShopAndKit_OpenFromHome_AndComeBack()
        {
            home.Screen.ShopButton.onClick.Invoke();
            Assert.IsTrue(controller.Shop.IsOpen);
            controller.Shop.Close();
            Assert.IsFalse(controller.Shop.IsOpen);
            Assert.IsTrue(home.IsOpen);

            home.Screen.KitButton.onClick.Invoke();
            Assert.IsTrue(controller.KitScreen.IsOpen);
            controller.KitScreen.Close();
            Assert.IsTrue(home.IsOpen);
        }

        [Test]
        public void Seen_OpensThePopup_AndNothingMovesUntilOk()
        {
            AskQuickly(1);
            BeSeen();

            Assert.IsTrue(home.Screen.SeenOpen);
            Vec2 guard = home.Sim.Guard.Pose.Position;
            for (int i = 0; i < Frames; i++) controller.Frame(Tick);
            Assert.AreEqual(guard.Y, home.Sim.Guard.Pose.Position.Y, Eps);
            Assert.AreEqual(home.Sim.Map.Home.X, home.Sim.PlayerPosition.X, Eps);

            home.Screen.OkButton.onClick.Invoke();

            Assert.IsFalse(home.Screen.SeenOpen);
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);
        }

        [Test]
        public void Seen_ChangesNoMoneyItemOrLife()
        {
            AskQuickly(1);
            Rest(0.5f);
            string before = store.Text;
            int saves = store.Saves;

            BeSeen();
            home.Screen.OkButton.onClick.Invoke();

            Assert.AreEqual(Untrusted(before), Untrusted(store.Text));
            Assert.AreEqual(saves + 1, store.Saves, "only the let-down trust is written");
        }

        // A first write also spells out the empty owned and worn parts, which say nothing new.
        static string Untrusted(string text) => Regex.Replace(text, @"\|trust=[^|]*|\|owned=(?=\|)|\|worn=(?=\|)", "");

        [Test]
        public void BeingSeen_NamesHim_AndPopsAfterOk()
        {
            AskQuickly(1);
            Rest(0.5f);
            BeSeen();
            int room = home.Sim.LetDownRoom;
            Assert.Greater(room, 0, "a request was lost");

            StringAssert.Contains(Strings.Get(Strings.Key.SeenLetDown, Roster.Name(room)), home.Screen.SeenText);
            Assert.AreEqual(1, home.Screen.Marks(room).Lit, "the mark is gone at once");
            Assert.IsTrue(home.Screen.PopShown(room));
            Assert.AreEqual("-1 trust", home.Screen.PopText(room));
            float before = home.Screen.PopPosition(room).y;
            for (int i = 0; i < Frames; i++) controller.Frame(Tick);
            Assert.AreEqual(before, home.Screen.PopPosition(room).y, Eps, "it waits behind the popup");

            home.Screen.OkButton.onClick.Invoke();
            for (int i = 0; i < 20; i++) controller.Frame(Tick);

            Assert.Greater(home.Screen.PopPosition(room).y, before, "now it floats up");
        }

        [Test]
        public void AJobForAPrisoner_PopsPlusOne_AndFillsAMark()
        {
            Assert.IsTrue(GoToAPrisoner(out int room));
            int before = home.Screen.Marks(room).Lit;

            JobHands.PlayAll(home.Job);

            Assert.AreEqual(before + 1, home.Screen.Marks(room).Lit);
            Assert.IsTrue(home.Screen.PopShown(room));
            Assert.AreEqual("+1 trust", home.Screen.PopText(room));
            home.Job.OkButton.onClick.Invoke();
            Rest(0.5f);
            Assert.IsTrue(home.Screen.PopShown(room));
            Rest(2f);
            Assert.IsFalse(home.Screen.PopShown(room), "it is gone after its time");
        }

        [Test]
        public void TrustAtFive_DoesNotPop()
        {
            Boot("1|money=cash:40|trust=told:524287,nico:5");
            Assert.IsTrue(GoToAPrisoner(out int room));
            Assert.AreEqual(1, room);

            JobHands.PlayAll(home.Job);

            Assert.AreEqual(5, home.Screen.Marks(room).Lit);
            Assert.IsFalse(home.Screen.PopShown(room));
        }

        [Test]
        public void TheMarks_ShowTheSavedTrust_FromTheFirstFrame()
        {
            Boot("1|money=cash:95|trust=told:524287,done:16,nico:0,tom:1,slick:2,doc:3,sam:4,red:5");
            AskQuickly(1);
            Assert.AreEqual(0, home.Screen.Marks(1).Lit);
            Assert.IsTrue(home.Screen.Marks(1).FrameShown);
            Assert.AreEqual(1, home.Screen.Marks(2).Lit);
            Assert.AreEqual(3, home.Screen.Marks(4).Lit);
            Assert.AreEqual(5, home.Screen.Marks(6).Lit);
            Assert.IsFalse(home.Screen.PopShown(1), "what was saved before is not news");
            Assert.AreEqual("Respected", home.Screen.BadgeText);
        }

        [Test]
        public void Buttons_DoNothingBehindThePopup()
        {
            AskQuickly(1);
            BeSeen();
            int asked = 0;
            home.LevelRequested += _ => asked++;
            home.ShopRequested += () => asked++;
            home.KitRequested += () => asked++;

            foreach (Button button in new[] { home.Screen.EscapeButton, home.Screen.JobsButton, home.Screen.KitButton, home.Screen.ShopButton })
                button.onClick.Invoke();

            Assert.AreEqual(0, asked);
            Assert.IsFalse(home.Levels.IsOpen);
            Assert.IsFalse(home.Jobs.IsOpen);
            Assert.IsFalse(controller.Shop.IsOpen);
            Assert.IsFalse(controller.KitScreen.IsOpen);
            Assert.IsTrue(home.IsOpen);
        }

        [Test]
        public void ALetter_StartsTheLaundry_FinishingPaysOnce_AndUsesItUp()
        {
            Assert.IsTrue(GoToAPrisoner(out int room), "the walk across the corridor should reach him unseen");
            Assert.IsTrue(home.Laundry.IsOpen);
            int money = controller.Save.Money;
            int pay = controller.Save.JobPay(JobCatalogue.Laundry);
            store.Saves = 0;

            SortEverything();

            Assert.AreEqual(money + pay, controller.Save.Money);
            Assert.AreEqual(1, store.Saves, "one write for the money and the count");
            Assert.IsFalse(home.Sim.Letters.Open(room), "used up as soon as it is done");
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);

            home.Laundry.OkButton.onClick.Invoke();

            Assert.IsFalse(home.Laundry.IsOpen);
            Assert.AreEqual(money + pay, controller.Save.Money, "leaving pays nothing more");
            Assert.AreEqual(1, store.Saves);
        }

        [TestCaseSource(nameof(ReadyJobs))]
        public void ALetter_OpensTheJobItNames_AndFinishingPaysThatJob_InOneWrite(string job)
        {
            Assert.IsTrue(GoToAPrisoner(out int room, job));
            Assert.AreEqual(job, home.Job.Job);
            int money = controller.Save.Money;
            int pay = controller.Save.JobPay(job);
            store.Saves = 0;

            JobHands.PlayAll(home.Job);

            Assert.AreEqual(money + pay, controller.Save.Money);
            Assert.AreEqual(1, store.Saves);
            StringAssert.Contains(job + ":1", store.Text);
            Assert.IsFalse(home.Sim.Letters.Open(room));
            home.Job.OkButton.onClick.Invoke();
            Assert.IsNull(home.Job);
            Assert.IsTrue(home.CanLeave);
        }

        [TestCaseSource(nameof(ReadyJobs))]
        public void FromTheList_EveryReadyJobOpens_AndGivingUpComesBackUnpaid(string job)
        {
            home.Screen.JobsButton.onClick.Invoke();
            home.Jobs.WorkButton(job).onClick.Invoke();
            Assert.AreEqual(job, home.Job.Job);
            Assert.IsTrue(home.Blocked);
            store.Saves = 0;

            JobHands.Play(home.Job);
            home.Job.BackButton.onClick.Invoke();

            Assert.AreEqual(0, store.Saves);
            Assert.IsNull(home.Job);
            Assert.IsTrue(home.Jobs.IsOpen);
        }

        [TestCase(JobCatalogue.Dishes)]
        [TestCase(JobCatalogue.Garden)]
        public void WhenTimeRunsOut_HeTriesAgainAtOnce_AndLosesNothing(string job)
        {
            Assert.IsTrue(GoToAPrisoner(out int room, job));
            string saved = store.Text;
            JobTask first = home.Task;
            home.Job.Step(100f);
            Assert.IsTrue(first.TimeUp);

            home.Job.OkButton.onClick.Invoke();

            Assert.AreEqual(job, home.Job.Job);
            Assert.AreNotSame(first, home.Task);
            Assert.IsFalse(home.Task.Over);
            Assert.AreEqual(saved, store.Text, "no money, no life and no count changed");
            Assert.IsTrue(home.Sim.Letters.Open(room));
            JobHands.PlayAll(home.Job);
            Assert.IsFalse(home.Sim.Letters.Open(room), "the letter is still worth the job");
        }

        [Test]
        public void BackFromTheTimeUpPanel_IsTheBackArrow_NothingIsPaidAndTheLetterStays()
        {
            Assert.IsTrue(GoToAPrisoner(out int room, JobCatalogue.Dishes));
            home.Job.Step(100f);
            Assert.IsTrue(home.Task.TimeUp);
            store.Saves = 0;

            home.Job.BackButton.onClick.Invoke();

            Assert.IsNull(home.Job);
            Assert.AreEqual(0, store.Saves);
            Assert.IsTrue(home.Sim.Letters.Open(room));
        }

        [Test]
        public void TheHomeClosing_ClosesTheJob_AndKeepsTheLetter()
        {
            Assert.IsTrue(GoToAPrisoner(out int room));

            home.Close();

            Assert.IsNull(home.Job);
            Assert.IsFalse(home.Laundry.IsOpen);
            Assert.IsTrue(home.Sim.Letters.Open(room));
        }

        // Every job in the catalogue is ready now, so the guard is tried with a name the catalogue does not have.
        const string NoSuchJob = "plumbing";

        [Test]
        public void ALetterForAJobWithNoGame_OpensTheLaundry()
        {
            Assert.IsTrue(GoToAPrisoner(out _, NoSuchJob));
            Assert.AreEqual(JobCatalogue.Laundry, home.Job.Job);
        }

        [Test]
        public void AskingTheListForAJobWithNoGame_OpensNothing()
        {
            home.Screen.JobsButton.onClick.Invoke();

            typeof(HomeController).GetMethod("Work", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(home, new object[] { NoSuchJob });

            Assert.IsNull(home.Job);
            Assert.IsTrue(home.Jobs.IsOpen);
        }

        [Test]
        public void GivingUp_PaysNothing_AndKeepsTheLetter()
        {
            Assert.IsTrue(GoToAPrisoner(out int room));
            int money = controller.Save.Money;
            store.Saves = 0;

            home.Laundry.BackButton.onClick.Invoke();

            Assert.IsFalse(home.Laundry.IsOpen);
            Assert.AreEqual(money, controller.Save.Money);
            Assert.AreEqual(0, store.Saves);
            Assert.IsTrue(home.Sim.Letters.Open(room));
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);
        }

        [Test]
        public void FromTheList_LeavingComesBackToTheList()
        {
            home.Screen.JobsButton.onClick.Invoke();
            Assert.IsTrue(home.Jobs.IsOpen);

            home.Jobs.WorkButton(JobCatalogue.Laundry).onClick.Invoke();
            Assert.IsTrue(home.Laundry.IsOpen);
            Assert.IsFalse(home.Jobs.IsOpen, "the list waits underneath, out of the way of the back key");
            Assert.IsTrue(home.Blocked);

            home.Laundry.BackButton.onClick.Invoke();
            Assert.IsFalse(home.Laundry.IsOpen);
            Assert.IsTrue(home.Jobs.IsOpen, "back to the list");
            Assert.AreEqual(PrisonState.Walking, home.Sim.State);

            home.Jobs.BackButton.onClick.Invoke();
            Assert.IsFalse(home.Jobs.IsOpen);
            Assert.IsFalse(home.Blocked);
        }

        [Test]
        public void FromTheList_FinishingPaysOnce_AndLeavesTheLettersAlone()
        {
            AskQuickly(1);
            Rest(0.5f);
            int letters = home.Sim.Letters.Count;
            store.Saves = 0;
            home.Screen.JobsButton.onClick.Invoke();
            home.Jobs.WorkButton(JobCatalogue.Laundry).onClick.Invoke();

            SortEverything();
            home.Laundry.OkButton.onClick.Invoke();

            Assert.AreEqual(1, store.Saves);
            Assert.AreEqual(letters, home.Sim.Letters.Count);
            Assert.IsTrue(home.Jobs.IsOpen);
            Assert.AreEqual(MoneyText.Of(controller.Save.Money), home.Jobs.BalanceText);
        }

        [Test]
        public void TheBackKey_ClosesOnlyTheTopScreen_AndDoesNothingOnTheHomeScreen()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            int asked = 0;
            home.LevelRequested += _ => asked++;
            home.ShopRequested += () => asked++;
            home.KitRequested += () => asked++;

            Press(keyboard.escapeKey);
            controller.Frame(Tick);
            Release(keyboard.escapeKey);
            Assert.IsTrue(home.IsOpen);
            Assert.AreEqual(0, asked);
            Assert.IsNull(controller.Sim);

            home.Screen.JobsButton.onClick.Invoke();
            home.Jobs.WorkButton(JobCatalogue.Laundry).onClick.Invoke();
            Press(keyboard.escapeKey);
            Update(home.Laundry);
            Update(home.Jobs);
            Release(keyboard.escapeKey);

            Assert.IsFalse(home.Laundry.IsOpen);
            Assert.IsTrue(home.Jobs.IsOpen, "one press leaves one screen");
        }

        [Test]
        public void BehindTheShopOrTheKit_TheEscapeAndTheJobsButtons_DoNothing()
        {
            AskQuickly(1);
            Rest(0.5f);
            var covers = new[] { new System.Action(() => controller.OpenShop()), () => controller.OpenKit() };
            var uncovers = new[] { new System.Action(() => controller.Shop.Close()), () => controller.KitScreen.Close() };
            for (int i = 0; i < covers.Length; i++)
            {
                covers[i]();
                Assert.IsTrue(controller.Shop.IsOpen || controller.KitScreen.IsOpen, "cover " + i);

                home.Screen.EscapeButton.onClick.Invoke();
                home.Screen.JobsButton.onClick.Invoke();

                Assert.IsNull(controller.Sim, "no attempt starts behind cover " + i);
                Assert.IsTrue(home.IsOpen, "the prison stays open behind cover " + i);
                Assert.IsFalse(home.Jobs.IsOpen, "no job list opens behind cover " + i);
                Assert.IsFalse(home.Levels.IsOpen, "no level list opens behind cover " + i);
                uncovers[i]();
            }
            home.Screen.JobsButton.onClick.Invoke();
            Assert.IsTrue(home.Jobs.IsOpen, "uncovered again, the button works");
        }

        [Test]
        public void BehindAFullScreen_NothingMoves()
        {
            AskQuickly(1);
            Rest(0.5f);
            Assert.IsTrue(WalkTo(home.Sim.Map.Door(0)));
            var screens = new System.Action[]
            {
                () => home.Screen.JobsButton.onClick.Invoke(),
                () => { home.Screen.JobsButton.onClick.Invoke(); home.Jobs.WorkButton(JobCatalogue.Laundry).onClick.Invoke(); },
                () => controller.OpenKit(),
                () => controller.OpenShop(),
            };
            var closers = new System.Action[]
            {
                () => home.Jobs.BackButton.onClick.Invoke(),
                () => { home.Laundry.BackButton.onClick.Invoke(); home.Jobs.BackButton.onClick.Invoke(); },
                () => controller.KitScreen.Close(),
                () => controller.Shop.Close(),
            };
            for (int i = 0; i < screens.Length; i++)
            {
                screens[i]();
                Assert.IsTrue(home.Blocked || controller.KitScreen.IsOpen || controller.Shop.IsOpen, "screen " + i + " should be open");
                Vec2 guard = home.Sim.Guard.Pose.Position;
                Vec2 player = home.Sim.PlayerPosition;
                int letters = home.Sim.Letters.Count;

                for (int frame = 0; frame < Frames; frame++) controller.Frame(Tick);

                Assert.AreEqual(guard.Y, home.Sim.Guard.Pose.Position.Y, Eps, "guard behind screen " + i);
                Assert.AreEqual(player.X, home.Sim.PlayerPosition.X, Eps, "player behind screen " + i);
                Assert.AreEqual(letters, home.Sim.Letters.Count, "letters behind screen " + i);
                closers[i]();
            }
        }

        [Test]
        public void ThePositionAndTheLetters_SurviveEveryVisit_AndALevelBringsHimHome()
        {
            AskQuickly(1);
            Rest(0.5f);
            Assert.IsTrue(WalkTo(home.Sim.Map.Door(0)));
            PrisonSim sim = home.Sim;
            Vec2 where = sim.PlayerPosition;
            int letters = sim.Letters.Count;
            Assert.Greater(letters, 0);

            controller.OpenShop();
            controller.Shop.Close();
            controller.OpenKit();
            controller.KitScreen.Close();
            home.Screen.JobsButton.onClick.Invoke();
            home.Jobs.WorkButton(JobCatalogue.Laundry).onClick.Invoke();
            home.Laundry.BackButton.onClick.Invoke();
            home.Jobs.BackButton.onClick.Invoke();

            Assert.AreSame(sim, home.Sim);
            Assert.AreEqual(where.X, sim.PlayerPosition.X, Eps);
            Assert.AreEqual(where.Y, sim.PlayerPosition.Y, Eps);
            Assert.AreEqual(letters, sim.Letters.Count);

            controller.StartAttempt(Seed);
            controller.GoHome();

            Assert.AreSame(sim, home.Sim, "the same prison, not a new one");
            Assert.AreEqual(sim.Map.Home.X, sim.PlayerPosition.X, Eps);
            Assert.AreEqual(sim.Map.Home.Y, sim.PlayerPosition.Y, Eps);
            Assert.AreEqual(letters, sim.Letters.Count);
            Assert.AreEqual(PrisonState.Walking, sim.State);
        }

        [Test]
        public void GoingHomeFromALevel_StopsTheLevelCompletely()
        {
            controller.StartAttempt(Seed, 1);
            StealthSim level = controller.Sim;
            level.Officers[0].RaiseAlert(level.PlayerPosition);
            for (int i = 0; i < MaxTicks && !controller.Hud.CaughtPanel.activeSelf; i++) controller.Advance(Vec2.Zero, Tick);
            float elapsed = level.Elapsed;

            controller.Hud.CaughtBackButton.onClick.Invoke();
            for (int i = 0; i < Frames; i++) controller.Frame(Tick);

            Assert.AreEqual(elapsed, level.Elapsed, 0f, "the old level does not run");
            Assert.IsFalse(Object.FindAnyObjectByType<ActorLayer>(FindObjectsInactive.Include).gameObject.activeSelf);
            Assert.IsFalse(Object.FindAnyObjectByType<LevelView>(FindObjectsInactive.Include).gameObject.activeSelf);
            Assert.IsFalse(controller.KitHud.gameObject.activeSelf);
            Assert.IsFalse(controller.Hud.CaughtPanel.activeSelf);
            Assert.IsFalse(Object.FindAnyObjectByType<Canvas>().transform.Find("TopBar").gameObject.activeSelf, "the level's bar is not on the prison");
        }

        [Test]
        public void AHomeFrame_DoesNotAllocate()
        {
            AskQuickly(1);
            Rest(0.5f);
            for (int i = 0; i < 5; i++) controller.Frame(Tick);

            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < Frames; i++) controller.HomeAdvance(new Vec2(i % 20 < 10 ? 0.5f : -0.5f, 0f), Tick);
            });

            Assert.AreEqual(0L, bytes);
        }

        [Test]
        public void AHomeFrame_WithPopsAndMixedTrust_DoesNotAllocate()
        {
            Boot("1|money=cash:95|trust=told:524287,done:16,nico:0,tom:1,slick:2,doc:3,sam:4,red:5,rookie:0,chef:3,ed:4");
            AskQuickly(1);
            Rest(0.5f);
            home.Screen.Pop(2, 1);
            home.Screen.Pop(3, -1);
            for (int i = 0; i < 5; i++) controller.Frame(Tick);

            long bytes = Allocations.During(() =>
            {
                for (int i = 0; i < Frames; i++) controller.HomeAdvance(new Vec2(i % 20 < 10 ? 0.5f : -0.5f, 0f), Tick);
            });

            Assert.AreEqual(0L, bytes);
        }

        [Test]
        public void NewClothes_ShowInThePrison()
        {
            Boot("1|money=cash:5000");
            controller.ShopModel.Tap("outfit_ninja");
            controller.ShopModel.Press();
            controller.ShopModel.Restore();

            Assert.AreEqual(controller.ShopModel.Worn, home.Look);
            Transform worn = home.View.transform.Find("Player/Figure/Torso");
            StringAssert.StartsWith("outfit_ninja", worn.GetComponent<SpriteRenderer>().sprite.name);
        }

        [Test]
        public void WhatIsWorn_CanBeSetBeforeThePrisonIsDrawn()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            controller = Object.FindAnyObjectByType<GameController>();
            controller.UseFixedScreen(1080, 2400);
            ShopServices.Override = () => new ShopServices(new MemoryWardrobeStore { Text = "1|money=cash:5000" }, new EditorPurchaseService());
            home = controller.Home;

            Assert.DoesNotThrow(controller.Boot, "the clothes are put on while the view is still empty");
            Assert.AreEqual(0, home.View.transform.childCount);
            controller.ShopModel.Tap("outfit_ninja");
            controller.ShopModel.Press();
            controller.ShopModel.Restore();
            Assert.DoesNotThrow(() => home.Wear(controller.ShopModel.Worn));

            controller.GoHome();

            StringAssert.StartsWith("outfit_ninja", home.View.transform.Find("Player/Figure/Torso").GetComponent<SpriteRenderer>().sprite.name);
        }

        [Test]
        public void ClosingAScreenWithTheSameTouch_NeitherStartsTheStick_NorPressesWhatIsBeneath()
        {
            home.Screen.JobsButton.onClick.Invoke();
            controller.Frame(Tick);
            BeginTouch(1, new Vector2(500f, 1200f), screen: screen);

            home.Jobs.BackButton.onClick.Invoke();
            controller.Frame(Tick);

            Assert.IsFalse(controller.Stick.Stick.Active, "the finger began on the list");
            Assert.IsTrue(home.IsOpen);
            Assert.IsNull(controller.Sim);
        }

        [Test]
        public void APause_LetsGoOfTheStick_AndLeavesThePopupWhereItWas()
        {
            AskQuickly(1);
            // The first free frame after arriving at the prison swallows a touch that was already down.
            controller.Frame(Tick);
            BeginTouch(1, new Vector2(300f, 900f), screen: screen);
            controller.Frame(Tick);
            Assert.IsTrue(controller.Stick.Stick.Active);

            Pause(true);
            Assert.IsFalse(controller.Stick.Stick.Active);
            Pause(false);

            EndTouch(1, new Vector2(300f, 900f), screen: screen);
            BeSeen();
            Pause(true);
            Pause(false);
            Assert.IsTrue(home.Screen.SeenOpen, "the popup waits for its button, not for the clock");
            Assert.AreEqual(PrisonState.Seen, home.Sim.State);
        }

        void Pause(bool paused) =>
            typeof(GameController).GetMethod("OnApplicationPause", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(controller, new object[] { paused });

        [Test]
        public void ATouchOnTheBottomButtons_NeverStartsTheStick_WhileOneAboveThemDoes()
        {
            controller.Frame(Tick);
            BeginTouch(1, new Vector2(300f, 100f), screen: screen);
            controller.Frame(Tick);
            Assert.IsFalse(controller.Stick.Stick.Active, "that is where the four buttons are");

            BeginTouch(2, new Vector2(300f, 900f), screen: screen);
            controller.Frame(Tick);
            Assert.IsTrue(controller.Stick.Stick.Active);
        }

        [Test]
        public void TheDay_ComesFromTheServices_AndAKnownOneShowsInTheList()
        {
            Boot(Start, new FixedDay { Today = 4 });

            home.Screen.JobsButton.onClick.Invoke();

            Assert.AreEqual(Strings.Get(Strings.Key.JobsSubDay, controller.Save.Economy.jobsAtFullPayPerDay), home.Jobs.SubText);
        }

        [Test]
        public void ADayThatChangesDuringTheLaundry_ShowsThePayThatArrives()
        {
            var days = new FixedDay { Today = 4 };
            Boot(Start, days);
            int full = controller.Save.JobPay(JobCatalogue.Laundry);
            for (int i = 0; i < controller.Save.Economy.jobsAtFullPayPerDay; i++) controller.Save.FinishJob(JobCatalogue.Laundry);
            int money = controller.Save.Money;
            home.Screen.JobsButton.onClick.Invoke();
            home.Jobs.WorkButton(JobCatalogue.Laundry).onClick.Invoke();

            days.Today = 5;
            SortEverything();

            Assert.AreEqual(money + full, controller.Save.Money);
            Assert.AreEqual(Strings.Get(Strings.Key.LaundryDone, MoneyText.Of(full)), home.Laundry.SortedText);
        }

        [Test]
        public void ASaveWithMovedTrust_ShowsTheNote_Once()
        {
            Boot(MovedTrust);
            var asked = new List<string>();
            home.LevelRequested += _ => asked.Add("level");
            home.KitRequested += () => asked.Add("kit");
            home.ShopRequested += () => asked.Add("shop");

            controller.Frame(Tick);

            Assert.IsTrue(home.Screen.NoteOpen);
            Assert.IsTrue(home.Blocked);
            Assert.IsFalse(home.CanLeave);
            Assert.AreEqual(0, store.Saves);
            Vec2 guard = home.Sim.Guard.Pose.Position;
            Vec2 player = home.Sim.PlayerPosition;
            for (int i = 0; i < Frames; i++) controller.Frame(Tick);
            Assert.AreEqual((guard.X, guard.Y), (home.Sim.Guard.Pose.Position.X, home.Sim.Guard.Pose.Position.Y));
            Assert.AreEqual((player.X, player.Y), (home.Sim.PlayerPosition.X, home.Sim.PlayerPosition.Y));
            foreach (Button button in new[] { home.Screen.EscapeButton, home.Screen.JobsButton, home.Screen.KitButton, home.Screen.ShopButton })
                button.onClick.Invoke();
            Assert.IsFalse(home.Levels.IsOpen || home.Jobs.IsOpen || controller.Shop.IsOpen || controller.KitScreen.IsOpen);
            Assert.AreEqual(0, asked.Count);

            home.Screen.NoteOkButton.onClick.Invoke();

            Assert.IsFalse(home.Screen.NoteOpen);
            Assert.AreEqual(1, store.Saves);
            StringAssert.Contains("told:1", store.Text);
            for (int i = 0; i < Frames; i++) controller.Frame(Tick);
            Assert.IsFalse(home.Screen.NoteOpen);
            Boot(store.Text);
            controller.Frame(Tick);
            Assert.IsFalse(home.Screen.NoteOpen);
        }

        [Test]
        public void AfterBeingSeen_TheNoteComesNext_AndThePopAfterIt()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            Boot(Untold);
            AskQuickly(1);
            Rest(0.5f);
            BeSeen();
            int room = home.Sim.LetDownRoom;
            Assert.Greater(room, 0, "a request was lost");
            Assert.IsTrue(home.Screen.SeenOpen);
            Assert.IsFalse(home.Screen.NoteOpen);

            Press(keyboard.escapeKey);
            Update(home.Screen);
            Assert.IsFalse(home.Screen.SeenOpen);
            Assert.IsFalse(home.Screen.NoteOpen);
            controller.Frame(Tick);
            Assert.IsTrue(home.Screen.NoteOpen);
            Update(home.Screen);
            Assert.IsTrue(home.Screen.NoteOpen, "the press that closed the popup does not close the note");
            float before = home.Screen.PopPosition(room).y;
            for (int i = 0; i < Frames; i++) controller.Frame(Tick);
            Assert.AreEqual(before, home.Screen.PopPosition(room).y, Eps, "it waits behind the note");

            typeof(HomeScreen).GetField("noteFrame", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(home.Screen, -1);
            Update(home.Screen);
            Release(keyboard.escapeKey);

            Assert.IsFalse(home.Screen.NoteOpen);
            Assert.IsTrue(controller.Save.Trust.Told);
            for (int i = 0; i < 20; i++) controller.Frame(Tick);
            Assert.Greater(home.Screen.PopPosition(room).y, before, "now it floats up");
        }

        [Test]
        public void ADueLoan_ComesBeforeTheNote()
        {
            Boot(Untold + "|trust=nico:3|loan=who:nico,lent:50,back:60,left:0,pays:1");

            controller.Frame(Tick);

            Assert.IsTrue(home.Outcome.IsOpen);
            Assert.IsFalse(home.Screen.NoteOpen);

            home.Outcome.OkButton.onClick.Invoke();
            controller.Frame(Tick);

            Assert.IsFalse(home.Outcome.IsOpen);
            Assert.IsTrue(home.Screen.NoteOpen);
        }

        [Test]
        public void TheNote_WaitsBehindTheShop()
        {
            Boot(Untold + "|trust=nico:3");
            controller.OpenShop();
            Assert.IsTrue(controller.Shop.IsOpen);

            controller.Frame(Tick);
            Assert.IsFalse(home.Screen.NoteOpen);

            controller.Shop.Close();
            controller.Frame(Tick);
            Assert.IsTrue(home.Screen.NoteOpen);
        }

        [Test]
        public void ClosingHomeUnread_ShowsTheNoteAgain()
        {
            Boot(MovedTrust);
            controller.Frame(Tick);
            Assert.IsTrue(home.Screen.NoteOpen);

            home.Close();

            Assert.IsFalse(home.Screen.NoteOpen);
            Assert.IsFalse(controller.Save.Trust.Told);
            home.Open();
            controller.Frame(Tick);
            Assert.IsTrue(home.Screen.NoteOpen);

            home.Close();
            var told = new PlayerSave(new MemoryWardrobeStore { Text = Start + ",nico:3" }, TestEconomy.Def());
            home.Bind(told, new UnknownDay(), Seed, controller.ListFor(told));
            home.Open();
            controller.Frame(Tick);
            Assert.IsFalse(home.Screen.NoteOpen);
        }

        // Frames as the game runs them, so whatever stands still behind a note stands still here too.
        void Run(float seconds)
        {
            for (float t = 0f; t < seconds; t += Tick) controller.Frame(Tick);
        }

        [Test]
        public void AnAngryPrisoner_Tells_AndTheFirstTimeTheGameSaysWho()
        {
            Boot("1|money=cash:40|trust=told:1,nico:0");
            Run(3f);
            Assert.IsFalse(home.Screen.NoteOpen);
            Run(4f);
            Assert.IsTrue(home.Screen.NoteOpen);
            Assert.AreEqual("Nico told the guard!", home.Screen.NoteTitleText);
            Assert.AreEqual(1, home.Screen.SpeechRoom);

            home.Screen.NoteOkButton.onClick.Invoke();
            StringAssert.Contains("told:3", store.Text);
            Boot(store.Text);
            bool spoke = false;
            for (int i = 0; i < 600; i++)
            {
                controller.Frame(Tick);
                spoke |= home.Screen.SpeechRoom == 1;
                Assert.IsFalse(home.Screen.NoteOpen);
            }
            Assert.IsTrue(spoke, "he still tells, only the note is over");
        }

        [Test]
        public void TheGift_ComesAtTrustFive_AndGoesBelowIt()
        {
            Boot("1|money=cash:40|trust=told:524287,doc:4,slick:5");
            Assert.IsFalse(home.Screen.SkillShown(4), "Doc is at four");
            Assert.IsTrue(home.Screen.SkillShown(3), "Slick is at five");

            controller.Save.Befriend(4, 5);
            home.ShowChange();
            Assert.IsTrue(home.Screen.SkillShown(4));

            controller.Save.Disappoint(3);
            home.ShowChange();
            Assert.IsFalse(home.Screen.SkillShown(3), "the sign goes with the skill");
            Assert.IsTrue(home.Screen.SkillShown(4));
        }

        [Test]
        public void TheCoverButton_SendsTheGuardToTheFriend()
        {
            Boot("1|money=cash:40|trust=told:524287,ed:4");
            controller.Frame(Tick);
            Assert.IsTrue(home.Screen.CoverShown);
            Assert.AreEqual("Ask Quiet Ed for help", home.Screen.CoverText);

            home.Screen.CoverButton.onClick.Invoke();
            Assert.AreEqual((9, false), (home.Sim.CoverRoom, home.Screen.CoverShown));
            home.Screen.CoverButton.onClick.Invoke();
            Assert.AreEqual((9, false), (home.Sim.CoverRoom, home.Screen.CoverShown));
        }

        [Test]
        public void TheCoverButton_ComesBackAfterALevel()
        {
            Boot("1|money=cash:40|trust=told:524287,ed:4");
            home.Screen.CoverButton.onClick.Invoke();
            Assert.IsFalse(home.Screen.CoverShown);
            controller.StartAttempt(Seed);
            controller.GoHome();
            Assert.IsTrue(home.Screen.CoverShown, "from the first picture on");
        }

        [Test]
        public void TheCoverButton_DoesNothingBehindTheShopOrANote()
        {
            Boot("1|money=cash:40|trust=told:524287,ed:4");
            controller.Frame(Tick);
            controller.OpenShop();
            home.Screen.CoverButton.onClick.Invoke();
            Assert.AreEqual(-1, home.Sim.CoverRoom, "behind the shop");
            controller.Shop.Close();

            Boot("1|money=cash:40|trust=told:129,ed:4");
            controller.Frame(Tick);
            Assert.IsTrue(home.Screen.NoteOpen);
            home.Screen.CoverButton.onClick.Invoke();
            Assert.AreEqual(-1, home.Sim.CoverRoom, "behind the note");

            home.Screen.NoteOkButton.onClick.Invoke();
            home.Screen.CoverButton.onClick.Invoke();
            Assert.AreEqual(9, home.Sim.CoverRoom, "read, it works");
        }

        [Test]
        public void APressOnTheCoverButton_DoesNotStartTheStick()
        {
            Box tap = new HomeLayout(1080f, 2400f).CoverTap;
            var middle = new Vector2(tap.X + tap.W / 2f, 2400f - tap.Y - tap.H / 2f);
            Boot("1|money=cash:40|trust=told:524287,ed:4");
            controller.Frame(Tick);
            controller.Frame(Tick);
            BeginTouch(1, middle, screen: screen);
            controller.Frame(Tick);
            Assert.IsFalse(controller.Stick.Stick.Active, "the button is there");
            EndTouch(1, middle, screen: screen);

            Boot(Start);
            controller.Frame(Tick);
            controller.Frame(Tick);
            BeginTouch(2, middle, screen: screen);
            controller.Frame(Tick);
            Assert.IsTrue(controller.Stick.Stick.Active, "with no friend the place is the stick's");
        }

        [Test]
        public void TheNotes_ComeOneByOne_InOrder_WithAPause()
        {
            Boot("1|money=cash:40|trust=told:262273,ed:4,doc:5,slick:5");
            controller.Frame(Tick);
            Assert.AreEqual((true, "Quiet Ed can help you"), (home.Screen.NoteOpen, home.Screen.NoteTitleText));
            StringAssert.Contains("Press \"Ask Quiet Ed for help\"", home.Screen.NoteText);
            Run(10f);
            home.Screen.NoteOkButton.onClick.Invoke();
            Run(5f);
            Assert.IsFalse(home.Screen.NoteOpen, "the time behind the note does not count");

            Run(1.5f);
            Assert.AreEqual((true, "Doc is your best friend"), (home.Screen.NoteOpen, home.Screen.NoteTitleText));
            StringAssert.Contains("+1 heart", home.Screen.NoteText);
            home.Screen.NoteOkButton.onClick.Invoke();
            Run(5f);
            Assert.IsFalse(home.Screen.NoteOpen);

            Run(1.5f);
            Assert.AreEqual((true, "Slick is your best friend"), (home.Screen.NoteOpen, home.Screen.NoteTitleText));
            StringAssert.Contains("20% less", home.Screen.NoteText);
            home.Screen.NoteOkButton.onClick.Invoke();
            Run(8f);
            Assert.IsFalse(home.Screen.NoteOpen);
            StringAssert.Contains("told:262301", store.Text);
        }

        [Test]
        public void HelpingAnEnemy_FloatsMinusOneAtTheOther_ThenExplainsOnce()
        {
            Boot("1|money=cash:40|trust=told:524255,nico:2,slick:3");
            Assert.IsTrue(GoToAPrisoner(out int room));
            Assert.AreEqual(1, room);
            JobHands.PlayAll(home.Job);
            home.Job.OkButton.onClick.Invoke();
            Assert.AreEqual((true, "+1 trust"), (home.Screen.PopShown(1), home.Screen.PopText(1)));
            Assert.AreEqual((true, "-1 trust"), (home.Screen.PopShown(3), home.Screen.PopText(3)));

            Run(1f);
            Assert.IsFalse(home.Screen.NoteOpen, "first the -1 floats up");
            Run(8f);
            Assert.AreEqual((true, "Slick is not happy"), (home.Screen.NoteOpen, home.Screen.NoteTitleText));
            StringAssert.Contains("Nico and Slick are enemies", home.Screen.NoteText);
            home.Screen.NoteOkButton.onClick.Invoke();

            Assert.IsTrue(GoToAPrisoner(out _));
            JobHands.PlayAll(home.Job);
            home.Job.OkButton.onClick.Invoke();
            Assert.IsTrue(home.Screen.PopShown(3));
            Run(10f);
            Assert.IsFalse(home.Screen.NoteOpen, "it was read");
        }

        [Test]
        public void GossipIsExplainedOnce()
        {
            Boot("1|money=cash:40|trust=told:524223,tom:4,ed:1");
            controller.Save.FinishJob(JobCatalogue.Laundry, 2);
            home.ShowChange();
            Run(8f);
            Assert.AreEqual((true, "Friends talk"), (home.Screen.NoteOpen, home.Screen.NoteTitleText));
            StringAssert.Contains("Old Tom and Quiet Ed are friends", home.Screen.NoteText);
            home.Screen.NoteOkButton.onClick.Invoke();

            controller.Save.FinishJob(JobCatalogue.Laundry, 2);
            home.ShowChange();
            Assert.IsTrue(home.Screen.PopShown(9));
            Run(10f);
            Assert.IsFalse(home.Screen.NoteOpen);
        }

        [Test]
        public void EachNewSkill_IsExplained_OneAVisit()
        {
            Boot("1|money=cash:40|trust=told:514047,nico:5,chef:5");
            controller.Frame(Tick);
            Assert.AreEqual((true, "Nico is your best friend"), (home.Screen.NoteOpen, home.Screen.NoteTitleText));
            StringAssert.Contains("50%", home.Screen.NoteText);
            home.Screen.NoteOkButton.onClick.Invoke();
            Run(10f);
            Assert.IsFalse(home.Screen.NoteOpen, "one a visit is enough");

            controller.StartAttempt(Seed);
            controller.GoHome();
            Run(8f);
            Assert.AreEqual((true, "Chef is your best friend"), (home.Screen.NoteOpen, home.Screen.NoteTitleText));
            StringAssert.Contains("20%", home.Screen.NoteText);
        }

        [Test]
        public void AFriendWithSomethingToGive_IsExplained()
        {
            Boot("1|money=cash:40|trust=told:524159,ed:4");
            controller.Frame(Tick);
            Assert.AreEqual((true, "Quiet Ed has something for you"), (home.Screen.NoteOpen, home.Screen.NoteTitleText));
            StringAssert.Contains("Talk to Quiet Ed", home.Screen.NoteText);
        }

        [Test]
        public void ASkillSign_ShowsForEveryPrisoner()
        {
            Boot("1|money=cash:40|trust=told:524287,nico:5,tom:5,slick:5,doc:5,sam:5,red:5,rookie:5,chef:5,ed:5");
            for (int room = 1; room < PrisonMap.Rooms; room++) Assert.IsTrue(home.Screen.SkillShown(room), "room " + room);
        }

        // A prison where nobody asks by himself.
        void Quiet()
        {
            var serialized = new SerializedObject(home);
            var config = Object.Instantiate(AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath));
            config.prison.firstLetterSeconds = 100000f;
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            home.Bind(controller.Save, new UnknownDay(), 1, controller.ListFor(controller.Save));
            home.Open();
        }

        const string Friend = "1|money=cash:40|trust=told:524287,nico:4";

        void StandBesideNico(string saved = Friend)
        {
            Boot(saved);
            Quiet();
            Assert.IsTrue(WalkTo(home.Sim.Map.Door(0)));
            Assert.IsFalse(home.Screen.TalkShown, "not from afar");
            Assert.IsTrue(WalkTo(home.Sim.Map.Spot(1)));
            Assert.IsTrue(home.Screen.TalkShown);
        }

        void OpenTheTalk()
        {
            StandBesideNico();
            home.Screen.TalkButton.onClick.Invoke();
            Assert.IsTrue(home.Friend.IsOpen);
            home.Friend.Step(1f);
        }

        [Test]
        public void BesideAFriend_TheTalkButtonShows_AndLeavesWithHim()
        {
            StandBesideNico();
            Assert.AreEqual("Talk to Nico", home.Screen.TalkText);
            Assert.AreEqual((PrisonState.Walking, false), (home.Sim.State, home.Blocked), "nothing opens by itself");
            Assert.IsTrue(WalkTo(home.Sim.Map.Door(1)));
            Assert.IsFalse(home.Screen.TalkShown);

            StandBesideNico();
            home.Screen.TalkButton.onClick.Invoke();
            Vec2 stood = home.Sim.PlayerPosition;
            Assert.IsTrue(home.Friend.IsOpen && home.Blocked);
            home.Friend.BackButton.onClick.Invoke();
            Assert.IsFalse(home.Friend.IsOpen || home.Blocked);
            Assert.AreEqual((PrisonState.Walking, stood.X, stood.Y), (home.Sim.State, home.Sim.PlayerPosition.X, home.Sim.PlayerPosition.Y));
        }

        [Test]
        public void ATalk_GivesTheItem_AndOwesAJob()
        {
            OpenTheTalk();
            store.Saves = 0;
            home.Friend.FavorButton.onClick.Invoke();
            Assert.AreEqual((1, 1), (store.Saves, controller.Save.Owned(KitItem.Smoke)));
            Assert.AreEqual("You got: Smoke can", home.Friend.RowText);
            Assert.AreEqual("You owe Nico one free job", home.Screen.HintText);
            home.Friend.FavorButton.onClick.Invoke();
            home.Friend.Step(1f);
            home.Friend.FavorButton.onClick.Invoke();
            Assert.AreEqual(1, controller.Save.Owned(KitItem.Smoke), "one thing for one job");
        }

        [Test]
        public void AStory_GivesAWay()
        {
            OpenTheTalk();
            store.Saves = 0;
            home.Friend.StoryButton.onClick.Invoke();
            Assert.AreEqual((1, 1), (store.Saves, controller.Save.Ties.Ways));
            Assert.AreEqual(Roster.Story(1), home.Friend.SpeechText);

            home.Friend.Step(1f);
            home.Friend.FavorButton.onClick.Invoke();
            home.Friend.Step(1f);
            home.Friend.OkButton.onClick.Invoke();
            controller.Frame(Tick);
            Assert.IsFalse(home.Friend.IsOpen || home.Screen.TalkShown, "there is nothing left to talk about");
        }

        const string FullFriend = "1|money=cash:40|trust=told:524287,nico:5";

        void TalkToAFullFriend(string more = "")
        {
            GameController.SeedOverride = Seed;
            StandBesideNico(FullFriend + more);
            home.Screen.TalkButton.onClick.Invoke();
            home.Friend.Step(1f);
        }

        [Test]
        public void EscapeWithNico_ExplainsOnce_ThenStarts()
        {
            TalkToAFullFriend();
            home.Friend.TogetherButton.onClick.Invoke();
            Assert.AreEqual((true, 0), (home.IsOpen, controller.Friend), "first the rules");
            StringAssert.Contains("You must both get out.", home.Friend.RulesText);
            home.Friend.Step(1f);
            home.Friend.GoButton.onClick.Invoke();
            Assert.AreEqual((false, false, 1), (home.IsOpen, home.Friend.IsOpen, controller.Friend));
            Assert.IsNotNull(controller.Sim.Friend);

            TalkToAFullFriend("|ties=free_ed:1");
            home.Friend.TogetherButton.onClick.Invoke();
            Assert.AreEqual((false, false, 1), (home.IsOpen, home.Friend.IsOpen, controller.Friend), "whoever got out once knows the rules");
        }

        [Test]
        public void NotNow_GoesBackToTheTalk()
        {
            TalkToAFullFriend();
            home.Friend.TogetherButton.onClick.Invoke();
            home.Friend.Step(1f);
            home.Friend.NotNowButton.onClick.Invoke();
            Assert.AreEqual((true, true, 0), (home.IsOpen, home.Friend.IsOpen, controller.Friend));
            Assert.AreEqual("", home.Friend.RulesText);
            Assert.IsTrue(home.Friend.TogetherButton.gameObject.activeSelf);
            home.Friend.BackButton.onClick.Invoke();
            Assert.IsFalse(home.Blocked);
        }

        [Test]
        public void TheTalkButton_StaysForAFullFriend()
        {
            StandBesideNico(FullFriend + "|ties=owe_nico:1,story_nico:1");
            home.Screen.TalkButton.onClick.Invoke();
            Assert.IsTrue(home.Friend.TogetherButton.gameObject.activeSelf);
        }

        [Test]
        public void TheNoteAboutEscaping_ComesOnce()
        {
            Boot("1|money=cash:40|trust=told:262143,nico:5");
            controller.Frame(Tick);
            Assert.AreEqual((true, "Escape with Nico"), (home.Screen.NoteOpen, home.Screen.NoteTitleText));
            StringAssert.Contains("he wants to escape with you", home.Screen.NoteText);
            StringAssert.Contains("Talk to Nico", home.Screen.NoteText);
            home.Screen.NoteOkButton.onClick.Invoke();
            StringAssert.Contains("told:524287", store.Text);
            controller.StartAttempt(Seed);
            controller.GoHome();
            Run(8f);
            Assert.IsFalse(home.Screen.NoteOpen);
        }

        [Test]
        public void BigSamsDoors_AreExplained()
        {
            Boot("1|money=cash:40|trust=told:393215,sam:5");
            controller.Frame(Tick);
            Assert.AreEqual((true, "Big Sam is your best friend"), (home.Screen.NoteOpen, home.Screen.NoteTitleText));
            StringAssert.Contains("heavy doors", home.Screen.NoteText);
        }

        [Test]
        public void TheFavorNote_WaitsForAFriendWithSomethingToGive()
        {
            Boot("1|money=cash:40|trust=told:524159,nico:5|ties=owe_nico:1,story_nico:1");
            Run(8f);
            Assert.IsFalse(home.Screen.NoteOpen, "he only wants to escape");
        }

        [Test]
        public void TheOwedJob_IsFree_AndSaysSo()
        {
            Boot(Friend + "|ties=owe_nico:1");
            Assert.AreEqual("You owe Nico one free job", home.Screen.HintText);
            Assert.IsTrue(GoToAPrisoner(out int room));
            Assert.AreEqual((1, "Free"), (room, home.Job.PayText));
            int money = controller.Save.Money;
            JobHands.PlayAll(home.Job);
            Assert.AreEqual("Done! You owe Nico nothing now.", home.Job.CountText);
            Assert.AreEqual((money, 5), (controller.Save.Money, controller.Save.Trust.Of(1)));
            Assert.AreEqual(Strings.Get(Strings.Key.PrisonHint), home.Screen.HintText);
        }

        [Test]
        public void TheTalkButton_DoesNothingBehindTheShop()
        {
            StandBesideNico();
            controller.OpenShop();
            Assert.IsTrue(controller.Shop.IsOpen);
            home.Screen.TalkButton.onClick.Invoke();
            Assert.IsFalse(home.Friend.IsOpen);
            controller.Shop.Close();
            home.Screen.TalkButton.onClick.Invoke();
            Assert.IsTrue(home.Friend.IsOpen);
        }

        [Test]
        public void APressOnTheTalkButton_DoesNotStartTheStick()
        {
            StandBesideNico();
            Box tap = new HomeLayout(1080f, 2400f).CoverTap;
            controller.Frame(Tick);
            controller.Frame(Tick);
            BeginTouch(1, new Vector2(tap.X + tap.W / 2f, 2400f - tap.Y - tap.H / 2f), screen: screen);
            controller.Frame(Tick);
            Assert.IsFalse(controller.Stick.Stick.Active);
        }

        [Test]
        public void ClosingHomeInATalk_LeavesNothingOpen()
        {
            OpenTheTalk();
            home.Close();
            Assert.IsFalse(home.Friend.IsOpen || home.Blocked);
            home.Open();
            Assert.AreEqual((PrisonState.Walking, true, false), (home.Sim.State, home.CanLeave, home.Screen.TalkShown));
        }

        [Test]
        public void AHomeFrameBesideAFriend_DoesNotAllocate()
        {
            StandBesideNico();
            for (int i = 0; i < 5; i++) controller.Frame(Tick);
            Assert.AreEqual(0L, Allocations.During(() =>
            {
                for (int i = 0; i < Frames; i++) controller.HomeAdvance(Vec2.Zero, Tick);
            }));
            Assert.IsTrue(home.Screen.TalkShown);
        }

        [Test]
        public void AHomeFrame_WithNotesStillToCome_DoesNotAllocate()
        {
            Boot("1|money=cash:40|trust=told:1,nico:3,ed:3");
            for (int i = 0; i < 5; i++) controller.Frame(Tick);
            Assert.AreEqual(0L, Allocations.During(() =>
            {
                for (int i = 0; i < Frames; i++) controller.HomeAdvance(Vec2.Zero, Tick);
            }));
        }

        [Test]
        public void ANoteOtherThanTrust_WaitsUntilHeIsInACell()
        {
            Boot("1|money=cash:40|trust=told:1");
            Assert.IsTrue(WalkTo(new Vec2(home.Sim.Map.CorridorX, home.Sim.Map.Door(0).Y)));
            controller.Save.Befriend(4, 5);
            home.ShowChange();
            controller.Frame(Tick);
            Assert.IsFalse(home.Sim.PlayerSafe);
            Assert.IsFalse(home.Screen.NoteOpen, "not in the corridor");

            Assert.IsTrue(WalkTo(home.Sim.Map.Door(0)));
            controller.Frame(Tick);
            Assert.IsTrue(home.Screen.NoteOpen);
        }

        [Test]
        public void AHomeFrame_WithASnitchAndACover_DoesNotAllocate()
        {
            Boot("1|money=cash:40|trust=told:524287,nico:0,ed:4");
            for (int i = 0; i < 600 && home.Screen.SpeechRoom != 1; i++) controller.Frame(Tick);
            Assert.AreEqual(1, home.Screen.SpeechRoom);
            Assert.AreEqual(0L, Allocations.During(() =>
            {
                for (int i = 0; i < Frames; i++) controller.HomeAdvance(Vec2.Zero, Tick);
            }), "while he tells");

            Assert.IsTrue(home.Sim.Cover());
            controller.HomeAdvance(Vec2.Zero, Tick);
            Assert.AreEqual(0L, Allocations.During(() =>
            {
                for (int i = 0; i < Frames; i++) controller.HomeAdvance(Vec2.Zero, Tick);
            }), "while the friend bangs");
        }

        sealed class FixedDay : IDaySource
        {
            public int? Today { get; set; }
        }
    }
}
