using System.Collections;
using System.Collections.Generic;
using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Hidden.Tests.PlayMode
{
    // The level for two with injected touches; the save is the test's own.
    public class TogetherPlayTests : InputTestFixture
    {
        const ulong KnownSeed = 7;
        const int CaptureFramerate = 60;
        const float FrameSeconds = 1f / CaptureFramerate;
        const int MaxSeconds = 90;
        const int SettleFrames = 90;
        const int WalkFrames = 60;
        const int Nico = 1;
        const int Thumb = 1;
        const int Tapper = 2;
        const float ArrivedDistance = 0.02f;
        const float LongSeconds = 1000f;
        // The machine's own screen may be wider than high, where the friend's button has no room.
        const int Width = 1080;
        const int Height = 2400;
        static readonly Vector2 Origin = new Vector2(Width * 0.5f, Height * 0.25f);

        readonly StealthConfig stealth = new StealthConfig();
        Touchscreen screen;
        GameController game;

        public override void TearDown()
        {
            ShopServices.Override = null;
            GameController.SeedOverride = null;
            Time.captureFramerate = 0;
            base.TearDown();
        }

        IEnumerator Boot()
        {
            var store = new MemoryWardrobeStore { Text = "1|money=cash:0|trust=told:524287,nico:5" };
            ShopServices.Override = () => new ShopServices(store, new NullPurchaseService());
            GameController.SeedOverride = KnownSeed;
            screen = InputSystem.AddDevice<Touchscreen>();
            Time.captureFramerate = CaptureFramerate;
            SceneManager.LoadScene("Game");
            yield return null;
            yield return null;
            game = Object.FindAnyObjectByType<GameController>();
            game.UseFixedScreen(Width, Height);
            Assert.IsTrue(game.Home.IsOpen, "the game opens at the prison");
            game.PlayTogether(Nico);
            Assert.IsNotNull(game.Sim?.Friend, "Nico did not come along");
            yield return null;
        }

        float Push => Width * stealth.stick.radiusScreenWidth * (stealth.move.walkFrom + stealth.move.runFrom) / 2f;

        [UnityTest]
        public IEnumerator BothWalkOut_WithARealThumb()
        {
            yield return Boot();
            IReadOnlyList<Cell> route = game.Level.Solution.Route;
            BeginTouch(Thumb, Origin, screen: screen);
            yield return null;
            Assert.IsTrue(game.Stick.Stick.Active);
            for (int frame = 0; frame < MaxSeconds * CaptureFramerate && game.Sim.Outcome == Outcome.Playing; frame++)
            {
                float at = (game.Sim.Elapsed + FrameSeconds) * stealth.move.walkSpeed;
                int from = Mathf.Min((int)at, route.Count - 1);
                int to = Mathf.Min(from + 1, route.Count - 1);
                Vec2 toward = Vec2.Lerp(route[from].Center, route[to].Center, at - (int)at) - game.Sim.PlayerPosition;
                float distance = toward.Length;
                MoveTouch(Thumb, distance < ArrivedDistance ? Origin : Origin + new Vector2(toward.X, toward.Y) / distance * Push, screen: screen);
                yield return null;
            }
            Assert.AreEqual(Outcome.Won, game.Sim.Outcome);
            for (int i = 0; i < SettleFrames; i++) yield return null;

            Assert.IsTrue(game.Escaped.IsOpen, "the end screen should be showing");
            Assert.IsTrue(game.Escaped.FriendShown, "two figures cheer");
            EndTouch(Thumb, Origin, screen: screen);
        }

        [UnityTest]
        public IEnumerator TheButton_TakesASecondFinger_WhileTheThumbWalks()
        {
            yield return Boot();
            // Nobody watches, so the walk can take the time the test needs.
            foreach (Officer officer in game.Sim.Officers) officer.Freeze(LongSeconds, Vec2.Zero);
            game.Sim.Jam(new JammerDef { seconds = LongSeconds });
            BeginTouch(Thumb, Origin, screen: screen);
            yield return null;
            MoveTouch(Thumb, Origin + Vector2.right * Push, screen: screen);
            for (int i = 0; i < WalkFrames; i++) yield return null;
            float before = game.Sim.PlayerPosition.X;

            Vector2 button = game.KitHud.CallCentre;
            BeginTouch(Tapper, button, screen: screen);
            yield return null;
            EndTouch(Tapper, button, screen: screen);
            yield return null;
            Assert.IsTrue(game.Sim.Friend.Waits);
            float stopped = game.Sim.Friend.Position.X;
            for (int i = 0; i < WalkFrames; i++) yield return null;

            Assert.AreEqual(stopped, game.Sim.Friend.Position.X, 1e-3f);
            Assert.Greater(game.Sim.PlayerPosition.X, before + 1f, "the thumb still walks him");
            EndTouch(Thumb, Origin, screen: screen);
        }
    }
}
