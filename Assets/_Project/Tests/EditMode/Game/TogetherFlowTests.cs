using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    // The level for two through the real scene and controller, on a save that is only a memory.
    public class TogetherFlowTests : InputTestFixture
    {
        const ulong Seed = 7;
        const float Tick = 1f / 60f;
        const int MaxTicks = 4000;
        const int PanelTicks = 200;
        const int Nico = 1;
        const int Sam = 5;
        const int Ed = 9;
        const int Thumb = 1;
        const int Other = 2;
        const float LongSeconds = 1000f;
        const string WithNico = "1|money=cash:0|trust=told:524287,nico:5";
        static readonly Cell HeavyDoor = new Cell(3, 10);
        static readonly Cell Corner = new Cell(10, 3);
        static readonly Cell Shadow = new Cell(10, 2);
        static readonly Cell Start = new Cell(1, 1);

        GameController controller;
        ActorLayer actors;
        MemoryWardrobeStore store;
        Touchscreen screen;

        public override void Setup()
        {
            base.Setup();
            screen = InputSystem.AddDevice<Touchscreen>();
            GameController.SeedOverride = Seed;
        }

        public override void TearDown()
        {
            GameController.SeedOverride = null;
            ShopServices.Override = null;
            base.TearDown();
        }

        void Boot(string saved)
        {
            store = new MemoryWardrobeStore { Text = saved };
            ShopServices.Override = () => new ShopServices(store, new EditorPurchaseService());
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            controller = Object.FindAnyObjectByType<GameController>();
            actors = Object.FindAnyObjectByType<ActorLayer>();
            controller.UseFixedScreen(1080, 2400);
            controller.Boot();
        }

        void PlayWith(int room, string saved = WithNico)
        {
            Boot(saved);
            controller.PlayTogether(room);
            Assert.IsNotNull(controller.Sim?.Friend, "nobody came along");
            controller.Frame(Tick);
        }

        void Advance(int ticks)
        {
            for (int i = 0; i < ticks; i++) controller.Advance(Vec2.Zero, Tick);
        }

        [TestCase(Tick)]
        [TestCase(1f / 20f)]
        public void FollowingThePromisedWay_GetsBothOut(float dt)
        {
            PlayWith(Nico);
            Assert.IsFalse(ScriptedWalk.FollowTheWay(controller, 10, dt), "ten frames are no way out");
            int ticks = 0;
            bool noticed = false;
            Assert.IsTrue(ScriptedWalk.FollowTheWay(controller, MaxTicks, dt, () =>
            {
                ticks++;
                noticed |= controller.Sim.Noticed;
            }));
            Assert.AreEqual((Outcome.Won, false), (controller.Sim.Outcome, noticed));
            Assert.AreEqual(controller.Level.Solution.Seconds, (ticks + 10) * dt, 1f, "at the pace it was made for");
        }

        // Nobody watches, so the walk can take the time the test needs.
        void StopTheGuards(int except = -1)
        {
            for (int i = 0; i < controller.Sim.Officers.Count; i++)
                if (i != except) controller.Sim.Officers[i].Freeze(LongSeconds, Vec2.Zero);
            controller.Sim.Jam(new JammerDef { seconds = LongSeconds });
        }

        void WalkTo(Cell cell) => Assert.IsTrue(ScriptedWalk.WalkTo(controller, cell, MaxTicks, Tick), "the walk to " + cell);

        void WinTogether()
        {
            StopTheGuards();
            WalkTo(controller.Level.Map.Exits[0]);
            for (int i = 0; i < PanelTicks && !controller.Escaped.IsOpen; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.IsTrue(controller.Escaped.IsOpen);
        }

        // One waits in the shadow, where nobody sees him; the other stands far away at the start. The guard goes to the one named.
        void LoseOne(bool friendInShadow, bool toFriend)
        {
            StopTheGuards(except: 0);
            if (friendInShadow)
            {
                WalkTo(Corner);
                controller.CallFriend();
                Assert.AreEqual(Shadow, Cell.Of(controller.Sim.Friend.Position), "the setup needs him in the shadow");
                WalkTo(Start);
            }
            else
            {
                controller.CallFriend();
                WalkTo(Corner);
            }
            Advance(2);
            StealthSim sim = controller.Sim;
            Assert.AreEqual((friendInShadow, !friendInShadow), (sim.Friend.Hidden, sim.Hidden));
            sim.Officers[0].RaiseAlert(toFriend ? sim.Friend.Position : sim.PlayerPosition);
            for (int i = 0; i < MaxTicks && sim.Outcome == Outcome.Playing; i++) controller.Advance(Vec2.Zero, Tick);
            Advance(2);
        }

        void WaitForThePanel()
        {
            for (int i = 0; i < PanelTicks && !controller.Hud.CaughtPanel.activeSelf; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.IsTrue(controller.Hud.CaughtPanel.activeSelf);
        }

        string PanelTitle() => controller.Hud.CaughtPanel.transform.Find("Title").GetComponent<Text>().text;

        [Test]
        public void TheLevelForTwo_Starts_WithHimBeside()
        {
            PlayWith(Nico);
            Assert.AreEqual((Nico, 0, "With Nico"), (controller.Friend, controller.LevelIndex, controller.Hud.LevelText));
            Assert.IsTrue(actors.HasFriend);
            Assert.IsFalse(controller.Home.IsOpen);
            Vec2 at = controller.Sim.Friend.Position;
            Assert.AreEqual(1f, Vec2.Distance(at, controller.Sim.PlayerPosition), 1e-3f);
            Vector3 drawn = actors.transform.Find("Friend").localPosition;
            Assert.AreEqual((at.X, at.Y), (drawn.x, drawn.y));
            Assert.IsTrue(controller.Level.Map.IsBlocked(HeavyDoor));
        }

        [Test]
        public void TheRules_AreTold_UntilTheFirstEscape()
        {
            PlayWith(Nico);
            Assert.AreEqual("\"Wait here\" makes Nico stay. \"Come\" calls him.", controller.KitHud.HintText);
            Advance(Mathf.CeilToInt(new KitViewConfig().hintSeconds / Tick) + 2);
            Assert.AreEqual("Only Big Sam can open the heavy door. He must be your best friend.", controller.KitHud.HintText);

            PlayWith(Nico, WithNico + "|ties=free_ed:1");
            Assert.AreEqual("", controller.KitHud.HintText);
        }

        [Test]
        public void AWayShown_IsExplainedAsWithoutItems()
        {
            PlayWith(Nico, WithNico + "|ties=ways:1");
            Assert.AreEqual(Strings.Get(Strings.Key.HintWay), controller.KitHud.HintText);
        }

        [Test]
        public void WithoutTrust_NothingStarts()
        {
            Boot("1|money=cash:0|trust=told:524287,nico:4");
            controller.PlayTogether(Nico);
            Assert.AreEqual(0, controller.Friend);
            Assert.IsNull(controller.Run);
        }

        [Test]
        public void TheListAndItsCounts_DoNotKnowIt()
        {
            Boot(WithNico);
            LevelList before = controller.ListFor(controller.Save);
            string ids = string.Join(",", before.Ids);
            string things = string.Join(",", before.ThingIds);
            StringAssert.DoesNotContain("together", ids);

            controller.PlayTogether(Nico);
            WinTogether();

            Assert.IsTrue(controller.Save.HasWon("together01"));
            LevelList after = controller.ListFor(controller.Save);
            Assert.AreEqual((ids, things), (string.Join(",", after.Ids), string.Join(",", after.ThingIds)));
            Assert.IsFalse(after.IsOpen(1), "it opens no other level");
        }

        [Test]
        public void TheButton_StopsAndCallsHim()
        {
            PlayWith(Nico);
            StopTheGuards();
            Assert.IsTrue(controller.KitHud.CallShown);
            Assert.AreEqual("Wait here", controller.KitHud.CallText);

            controller.CallFriend();
            WalkTo(new Cell(6, 1));
            Assert.AreEqual("Come", controller.KitHud.CallText);
            Assert.AreEqual(1.5f, controller.Sim.Friend.Position.X, 1e-3f);

            controller.CallFriend();
            Advance(180);
            Assert.AreEqual("Wait here", controller.KitHud.CallText);
            Assert.AreEqual(5.5f, controller.Sim.Friend.Position.X, 0.2f);
        }

        [Test]
        public void ASecondFinger_StopsHim_WhileTheThumbWalks()
        {
            PlayWith(Nico);
            StopTheGuards();
            BeginTouch(Thumb, new Vector2(300f, 700f), screen: screen);
            controller.Frame(Tick);
            MoveTouch(Thumb, new Vector2(400f, 700f), screen: screen);
            for (int i = 0; i < 60; i++) controller.Frame(Tick);
            float before = controller.Sim.PlayerPosition.X;

            Vector2 button = controller.KitHud.CallCentre;
            BeginTouch(Other, button, screen: screen);
            controller.Frame(Tick);
            EndTouch(Other, button, screen: screen);
            controller.Frame(Tick);
            float stopped = controller.Sim.Friend.Position.X;
            for (int i = 0; i < 60; i++) controller.Frame(Tick);

            Assert.IsTrue(controller.Sim.Friend.Waits);
            Assert.AreEqual(stopped, controller.Sim.Friend.Position.X, 1e-3f);
            Assert.Greater(controller.Sim.PlayerPosition.X, before + 1f, "the player walks on");
        }

        [Test]
        public void AtTheExitAlone_HeIsWaitedFor_OrCalled()
        {
            PlayWith(Nico);
            StopTheGuards();
            controller.CallFriend();
            WalkTo(controller.Level.Map.Exits[0]);
            Advance(1);
            Assert.AreEqual(Outcome.Playing, controller.Sim.Outcome);
            Assert.AreEqual("Press \"Come\" to call Nico.", controller.KitHud.HintText);
            Advance(300);
            Assert.AreEqual("Press \"Come\" to call Nico.", controller.KitHud.HintText, "it stays for as long as it is true");

            controller.CallFriend();
            Advance(1);
            Assert.AreEqual("Wait for Nico", controller.KitHud.HintText);
            for (int i = 0; i < MaxTicks && !controller.Run.Over; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.AreEqual(Outcome.Won, controller.Sim.Outcome);
            Assert.AreEqual("", controller.KitHud.HintText);
        }

        [Test]
        public void BothOut_PaysOnce_AndShowsTwo()
        {
            PlayWith(Nico);
            WinTogether();
            EscapedScreen end = controller.Escaped;
            Assert.AreEqual("You both escaped!", end.TitleText);
            Assert.IsTrue(end.FriendShown);
            string[] rows = Enumerable.Range(0, end.RowCount).Select(end.RowText).ToArray();
            CollectionAssert.Contains(rows, "Escaped together");
            Assert.AreEqual("+60", end.RowAmount(System.Array.IndexOf(rows, "Escaped together")));

            controller.PlayTogether(Nico);
            WinTogether();
            CollectionAssert.DoesNotContain(Enumerable.Range(0, end.RowCount).Select(end.RowText), "Escaped together");
            Assert.IsTrue(end.FriendShown);
        }

        [Test]
        public void WhenHeIsCaught_ThePanelSaysSo_AndOneHeartGoes()
        {
            PlayWith(Nico);
            LoseOne(friendInShadow: true, toFriend: true);
            Assert.AreEqual((Outcome.Caught, true, 2), (controller.Sim.Outcome, controller.Sim.FriendHit, controller.Run.Lives));
            StealthSim lost = controller.Sim;
            for (int i = 0; i < PanelTicks && controller.Sim == lost; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.AreNotSame(lost, controller.Sim);
            Assert.IsFalse(controller.Sim.Friend.Waits, "a new try starts with him behind");

            controller.StartAttempt(Seed, 1);
            LoseOne(friendInShadow: true, toFriend: true);
            WaitForThePanel();
            Assert.AreEqual("They caught Nico!", PanelTitle());

            controller.StartAttempt(Seed, 1);
            LoseOne(friendInShadow: false, toFriend: false);
            WaitForThePanel();
            Assert.AreEqual("Caught!", PanelTitle());
        }

        [Test]
        public void WhenTheFriendIsShot_ThePlayerStands()
        {
            PlayWith(Ed, "1|money=cash:0|trust=told:524287,ed:5");
            controller.StartAttempt(Seed, 1);
            LoseOne(friendInShadow: false, toFriend: true);
            Assert.AreEqual((Outcome.Shot, true), (controller.Sim.Outcome, controller.Sim.FriendHit));
            Assert.AreEqual((FigureClip.Down, FigureClip.Caught), (actors.FriendClip, actors.PlayerClip));
            Bounds streak = actors.transform.Find("Tracer").GetComponent<SpriteRenderer>().bounds;
            Vector3 friend = actors.transform.Find("Friend").position;
            Vector3 officer = actors.transform.Find("Officer0").position;
            Assert.AreEqual((friend.x + officer.x) / 2f, streak.center.x, 0.6f, "the bullet flies to the one who was hit");
            WaitForThePanel();
            Assert.AreEqual("They shot Quiet\u00A0Ed!", PanelTitle());

            controller.StartAttempt(Seed, 1);
            LoseOne(friendInShadow: true, toFriend: false);
            Assert.AreEqual((Outcome.Shot, false), (controller.Sim.Outcome, controller.Sim.FriendHit));
            Assert.AreEqual((FigureClip.Caught, FigureClip.Down), (actors.FriendClip, actors.PlayerClip));
            WaitForThePanel();
            Assert.AreEqual("Shot!", PanelTitle());
        }

        [Test]
        public void ANameOfTwoWords_IsNeverBroken()
        {
            Boot(WithNico);
            Text title = controller.Hud.CaughtPanel.transform.Find("Title").GetComponent<Text>();
            foreach (int room in new[] { 2, Sam, Ed })
            {
                controller.Hud.Show(Outcome.Caught, Roster.Name(room));
                string words = title.text;
                var drawn = new TextGenerator();
                drawn.Populate(words, title.GetGenerationSettings(title.rectTransform.rect.size));
                int first = words.IndexOf(Roster.Name(room).Substring(0, 3), System.StringComparison.Ordinal);
                Assert.AreEqual(LineOf(drawn, first), LineOf(drawn, words.Length - 1), words);
                Assert.AreEqual(words.Length, drawn.characterCountVisible, words);
                int gap = words.LastIndexOfAny(new[] { ' ', '\u00A0' });
                Assert.Greater(drawn.characters[gap].charWidth, 0f, "the font leaves no gap in " + words);
            }
        }

        static int LineOf(TextGenerator drawn, int character)
        {
            int line = 0;
            while (line + 1 < drawn.lineCount && drawn.lines[line + 1].startCharIdx <= character) line++;
            return line;
        }

        [Test]
        public void TryAgain_KeepsHim()
        {
            PlayWith(Nico);
            controller.StartAttempt(Seed, 1);
            LoseOne(friendInShadow: true, toFriend: true);
            WaitForThePanel();

            controller.Hud.CaughtButton.onClick.Invoke();

            Assert.AreEqual((Nico, Outcome.Playing, 3), (controller.Friend, controller.Sim.Outcome, controller.Run.Lives));
            Assert.IsTrue(actors.HasFriend);
            Assert.AreEqual("With Nico", controller.Hud.LevelText);
        }

        [Test]
        public void GoingHome_ForgetsHim()
        {
            PlayWith(Nico);
            WinTogether();
            controller.Escaped.BackButton.onClick.Invoke();
            Assert.AreEqual(0, controller.Friend);
            Assert.IsTrue(controller.Home.IsOpen);

            controller.Play(0);
            controller.Frame(Tick);

            Assert.IsNull(controller.Sim.Friend);
            Assert.IsFalse(actors.HasFriend || controller.KitHud.CallShown || controller.Pad.Calls);
            Assert.AreEqual("Level 1", controller.Hud.LevelText);
            WinTogether();
            Assert.IsFalse(controller.Escaped.FriendShown);
            Assert.AreEqual("Level 1: escaped!", controller.Escaped.TitleText);
        }

        [Test]
        public void BigSam_OpensTheDoor_AlsoAfterAPlayedLevel()
        {
            PlayWith(Nico);
            Assert.IsTrue(controller.Level.Map.IsBlocked(HeavyDoor));
            controller.GoHome();
            controller.Save.Befriend(Sam, 5);

            controller.PlayTogether(Nico);

            Assert.IsFalse(controller.Level.Map.IsBlocked(HeavyDoor));
            controller.Frame(Tick);
            Advance(Mathf.CeilToInt(new KitViewConfig().hintSeconds / Tick) + 2);
            Assert.AreEqual("Big Sam opened the heavy door. It is a short way.", controller.KitHud.HintText);
        }

        [Test]
        public void TheFriend_WearsHisOwnClothes()
        {
            Boot(WithNico);
            Assert.IsTrue(Catalogue.TryGet("outfit_gold", out ItemDef gold));
            actors.Wear(Look.Default.With(gold));
            controller.PlayTogether(Nico);
            Advance(2);
            StringAssert.StartsWith("outfit_gold_torso", actors.transform.Find("Player/Figure/Torso").GetComponent<SpriteRenderer>().sprite.name);
            StringAssert.StartsWith("outfit_classic_torso", actors.transform.Find("Friend/Figure/Torso").GetComponent<SpriteRenderer>().sprite.name);
            StringAssert.StartsWith("inmate_nico", actors.transform.Find("Friend/Figure/NearHand").GetComponent<SpriteRenderer>().sprite.name);
        }

        [Test]
        public void WalkingAway_HeShowsNoFace()
        {
            PlayWith(Ed, "1|money=cash:0|trust=told:524287,ed:5");
            StopTheGuards();
            SpriteRenderer head = actors.transform.Find("Friend/Figure/Head").GetComponent<SpriteRenderer>();
            Assert.AreEqual("inmate_ed_back", head.sprite.name, "both start facing up");
            WalkTo(new Cell(6, 1));
            Assert.AreEqual("inmate_ed_head", head.sprite.name);
        }

        // The widest title with a friend's extra heart leaves the least room.
        [TestCase(966f, 2147f)]
        [TestCase(1080f, 1920f)]
        public void TheMoney_KeepsItsLine_BesideTheLongestTitle(float width, float height)
        {
            Boot("1|money=cash:9999999|trust=told:524287,ed:5,doc:5");
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(width, height);
            controller.PlayTogether(Ed);
            Assert.AreEqual(4, controller.Hud.HeartCount);
            Text money = controller.Hud.MoneyLabel;
            Assert.Greater(money.rectTransform.rect.width, 0f, "the hearts lie on it");
            var drawn = new TextGenerator();
            drawn.Populate(money.text, money.GetGenerationSettings(money.rectTransform.rect.size));
            Assert.AreEqual((1, money.text.Length), (drawn.lineCount, drawn.characterCountVisible));
            // The font, and so the size that fits, differs between computers.
            Assert.GreaterOrEqual(drawn.fontSizeUsedForBestFit, 30);
        }

        [Test]
        public void AFrameWithAFriend_DoesNotAllocate()
        {
            PlayWith(Nico);
            StopTheGuards();
            var sticks = new[] { new Vec2(0.5f, 0f), new Vec2(0f, 0.5f), new Vec2(-0.5f, 0f), new Vec2(0f, -0.5f) };
            for (int i = 0; i < 240; i++) controller.Advance(sticks[i / 20 % 4], Tick);
            controller.CallFriend();
            Advance(2);
            controller.CallFriend();
            Assert.AreEqual(0L, Allocations.During(() =>
            {
                for (int i = 0; i < 240; i++) controller.Advance(sticks[i / 20 % 4], Tick);
            }));
        }

        // The words as they are really set, in the narrowest place there is for them.
        [TestCase(1080, 1920)]
        [TestCase(1080, 2400)]
        [TestCase(1536, 2048)]
        [TestCase(1840, 2208)]
        [TestCase(2076, 2152)]
        public void EveryWord_FitsBesideTwoItems(int width, int height)
        {
            PlayWith(Ed, "1|money=cash:0,bottle:1,jammer:1,take:bottle.jammer|trust=told:524287,ed:5");
            float scale = Mathf.Pow(2f, 0.5f * (Mathf.Log(width / 1080f, 2f) + Mathf.Log(height / 1920f, 2f)));
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.scaleFactor = scale;
            controller.UseFixedScreen(width, height);
            controller.Frame(Tick);
            string ed = Roster.Name(Ed);
            Text hint = controller.KitHud.Hint;
            foreach (string words in new[]
            {
                Strings.Get(Strings.Key.TogetherPress, ed), Strings.Get(Strings.Key.TogetherMissing, ed), Strings.Get(Strings.Key.TogetherCall, ed),
                Strings.Get(Strings.Key.HintDoorShut), Strings.Get(Strings.Key.HintDoorOpen), Strings.Get(Strings.Key.HintWay), Strings.Get(Strings.Key.HintWayItems),
                Strings.Get(Strings.Key.HintThrow), Strings.Get(Strings.Key.HintLetGo), Strings.Get(Strings.Key.HintCancel),
                Strings.Get(Strings.Key.HintJammed), Strings.Get(Strings.Key.HintNoCamera),
            })
                Assert.IsTrue(Fits(hint, words), words);
            Transform label = controller.KitHud.transform.Find("Call/CallLabel");
            if (width > height * 2f / 3f) Assert.AreNotEqual(new ViewConfig().wall, label.parent.GetComponent<Image>().color, "it is lost on the wall it lies on");
            foreach (string key in new[] { Strings.Key.TogetherWait, Strings.Key.TogetherCome }) Assert.IsTrue(Fits(label.GetComponent<Text>(), Strings.Get(key)), key);
            Text title = controller.Hud.CaughtPanel.transform.Find("Title").GetComponent<Text>();
            foreach (string key in new[] { Strings.Key.TogetherCaught, Strings.Key.TogetherShot }) Assert.IsTrue(Fits(title, Strings.Get(key, ed)), key);
        }

        static bool Fits(Text text, string words)
        {
            var drawn = new TextGenerator();
            drawn.Populate(words, text.GetGenerationSettings(text.rectTransform.rect.size));
            return text.resizeTextForBestFit && drawn.characterCountVisible == words.Length;
        }
    }
}
