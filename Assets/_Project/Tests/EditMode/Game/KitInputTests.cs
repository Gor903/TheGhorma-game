using Hidden.Core;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hidden.Tests.Game
{
    // Simulated fingers against the real input component, one Poll per game frame.
    public class KitInputTests : InputTestFixture
    {
        const int Thumb = 1;
        const float Radius = 50f;
        const float FullDrag = 250f;
        static readonly Vector2 Button = new Vector2(700f, 200f);
        static readonly Vector2 Up = new Vector2(0f, 150f);

        GameObject host;
        KitInput input;

        public static KitPad PadWithBottle(Vector2 button)
        {
            var pad = new KitPad();
            Fill(pad, button);
            return pad;
        }

        static void Fill(KitPad pad, Vector2 button)
        {
            pad.Bind(new Kit(new PlayerSave(new MemoryWardrobeStore(), TestEconomy.Def())));
            pad.Lay(0, new Vec2(button.x, button.y), Radius, FullDrag);
        }

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Touchscreen>();
            host = new GameObject("Input");
            input = host.AddComponent<KitInput>();
            Fill(input.Pad, Button);
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(host);
            base.TearDown();
        }

        void HoldAndDrag()
        {
            BeginTouch(Thumb, Button);
            input.Poll(true);
            MoveTouch(Thumb, Button + Up);
            input.Poll(true);
        }

        [Test]
        public void HoldDragLetGo_Throws()
        {
            HoldAndDrag();
            Assert.IsTrue(input.Pad.Aiming);
            EndTouch(Thumb, Button + Up);
            input.Poll(true);

            Assert.IsTrue(input.Pad.TryTakeThrow(out int slot, out Vec2 aim));
            Assert.AreEqual(0, slot);
            Assert.AreEqual(0.5f, aim.Y, 1e-3f);
        }

        [Test]
        public void ATouchTheSystemTakes_ThrowsNothing()
        {
            HoldAndDrag();
            CancelTouch(Thumb, Button + Up);
            input.Poll(true);
            Assert.IsFalse(input.Pad.TryTakeThrow(out _, out _));
            Assert.IsFalse(input.Pad.Aiming);
        }

        [Test]
        public void AFingerHeldThroughCancel_MustLiftBeforeItCanPressAgain()
        {
            HoldAndDrag();
            input.Cancel();
            input.Poll(true);
            Assert.Less(input.Pad.HeldSlot, 0);
            EndTouch(Thumb, Button + Up);
            input.Poll(true);
            Assert.IsFalse(input.Pad.TryTakeThrow(out _, out _));
        }

        [Test]
        public void LosingFocus_ThrowsNothing()
        {
            HoldAndDrag();
            input.OnApplicationFocus(false);
            EndTouch(Thumb, Button + Up);
            input.Poll(true);
            Assert.IsFalse(input.Pad.TryTakeThrow(out _, out _));
        }

        [Test]
        public void ATapBetweenTwoPolls_StillCounts_Once()
        {
            var save = new PlayerSave(new MemoryWardrobeStore { Text = "1|money=cash:0,shock:2,take:shock" }, TestEconomy.Def());
            input.Pad.Bind(new Kit(save));
            input.Pad.Lay(1, new Vec2(Button.x, Button.y), Radius, FullDrag);
            input.Poll(true);
            BeginTouch(Thumb, Button);
            EndTouch(Thumb, Button);

            input.Poll(true);
            Assert.IsTrue(input.Pad.TryTakeTap(out _));
            input.Poll(true);
            Assert.IsFalse(input.Pad.TryTakeTap(out _));
        }

        [Test]
        public void ATapSeenGoingDown_DoesNotCountAgainWhenItLifts()
        {
            var save = new PlayerSave(new MemoryWardrobeStore { Text = "1|money=cash:0,shock:2,take:shock" }, TestEconomy.Def());
            input.Pad.Bind(new Kit(save));
            input.Pad.Lay(1, new Vec2(Button.x, Button.y), Radius, FullDrag);
            BeginTouch(Thumb, Button);
            input.Poll(true);
            Assert.IsTrue(input.Pad.TryTakeTap(out _));
            EndTouch(Thumb, Button);
            input.Poll(true);
            Assert.IsFalse(input.Pad.TryTakeTap(out _));
        }

        static void AddCall(KitPad pad)
        {
            pad.Bind(new Kit(), true);
            pad.LayCall(new Vec2(50f, 50f), new Vec2(280f, 110f));
        }

        static readonly Vector2 OnCall = new Vector2(100f, 100f);

        [Test]
        public void TheCallButton_WorksWithASecondFinger_AndAQuickTap()
        {
            AddCall(input.Pad);
            BeginTouch(Thumb, new Vector2(400f, 600f));
            input.Poll(true);
            Assert.IsFalse(input.Pad.TryTakeCall());
            BeginTouch(2, OnCall);
            input.Poll(true);
            Assert.IsTrue(input.Pad.TryTakeCall());
            Assert.IsFalse(input.Pad.TryTakeCall(), "one press is one call");
            EndTouch(2, OnCall);
            input.Poll(true);
            Assert.IsFalse(input.Pad.TryTakeCall());

            BeginTouch(3, OnCall);
            EndTouch(3, OnCall);
            input.Poll(true);
            Assert.IsTrue(input.Pad.TryTakeCall(), "down and up between two frames");
        }

        [Test]
        public void AFingerHeldThroughALostLife_CallsNobody()
        {
            AddCall(input.Pad);
            BeginTouch(Thumb, OnCall);
            input.Poll(true);
            input.Cancel();
            input.Poll(true);
            EndTouch(Thumb, OnCall);
            input.Poll(true);
            Assert.IsFalse(input.Pad.TryTakeCall());
        }

        [Test]
        public void WithoutAFriend_ThatPlaceIsNoButton()
        {
            input.Pad.LayCall(new Vec2(50f, 50f), new Vec2(280f, 110f));
            Assert.IsFalse(input.Pad.Calls || input.Pad.Covers(new Vec2(OnCall.x, OnCall.y)));
        }

        [Test]
        public void TheMouse_AimsToo_WhenThereIsNoTouchscreen()
        {
            InputSystem.RemoveDevice(Touchscreen.current);
            var mouse = InputSystem.AddDevice<Mouse>();
            Set(mouse.position, Button);
            Press(mouse.leftButton);
            input.Poll(true);
            Set(mouse.position, Button + Up);
            input.Poll(true);
            Assert.IsTrue(input.Pad.Aiming);
            Release(mouse.leftButton);
            input.Poll(true);
            Assert.IsTrue(input.Pad.TryTakeThrow(out _, out _));
        }
    }
}
