using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    // The friend's button, the hint and the items share the strip under the board.
    public class CallLayoutTests
    {
        const float Eps = 0.01f;

        [Test]
        public void EveryPiece_HasItsOwnPlace(
            [Values("1080x1920", "1080x2160", "1080x2400", "1440x3088")] string screen, [Values(0f, 40f)] float inset, [Values(0, 1, 2)] int items)
        {
            string[] size = screen.Split('x');
            int width = int.Parse(size[0]);
            int height = int.Parse(size[1]);
            float scale = width / 1080f;
            float free = CameraFit.Compute(12f, 15f, (float)width / height, 0.08f).ScreenY(0f, height);
            var buttons = new KitButtonsLayout(width, height, 0f, inset, free);
            float right = items == 0 ? width : buttons.Centre(2 - items).X - buttons.Size / 2f;
            var call = new CallLayout(width, 0f, inset, right, free);
            var hint = new KitHintLayout(width, call.HintLeft, call.HintBottom, right, free);

            Assert.IsTrue(call.X >= 0f && call.Y >= inset && call.X + call.W <= right - Eps && call.Y + call.H <= free, "the button");
            Assert.IsTrue(hint.X >= 0f && hint.Y >= inset && hint.X + hint.W <= right && hint.Y + hint.H <= free, "the hint");
            bool beside = hint.X >= call.X + call.W - Eps;
            bool above = hint.Y >= call.Y + call.H - Eps;
            Assert.IsTrue(beside || above, "the hint lies on the button");
            Assert.GreaterOrEqual(call.H / scale, 80f, "a thumb needs that much");
            Assert.GreaterOrEqual(call.W / scale, 280f);
            Assert.IsTrue(hint.W / scale >= 300f && hint.H / scale >= 100f || hint.W / scale >= 200f && hint.H / scale >= 250f, "hint " + hint.W / scale + " x " + hint.H / scale);
        }

        // On these the board reaches down to the edge, so the button may lie on it, as the items do.
        [Test]
        public void OnAWideScreen_ItCanStillBePressed(
            [Values("1536x2048", "1840x2208", "2076x2152")] string screen, [Values(0f, 40f)] float inset, [Values(0, 1, 2)] int items)
        {
            string[] size = screen.Split('x');
            int width = int.Parse(size[0]);
            int height = int.Parse(size[1]);
            float scale = width / 1080f;
            float free = CameraFit.Compute(12f, 15f, (float)width / height, 0.08f).ScreenY(0f, height);
            Assert.Less(free, 80f * scale, "no room under the board");
            var buttons = new KitButtonsLayout(width, height, 0f, inset, free);
            float right = items == 0 ? width : buttons.Centre(2 - items).X - buttons.Size / 2f;
            var call = new CallLayout(width, 0f, inset, right, free);
            var hint = new KitHintLayout(width, call.HintLeft, call.HintBottom, right, call.HintTop);

            Assert.GreaterOrEqual(call.H / scale, 80f - Eps);
            Assert.GreaterOrEqual(call.W / scale, 280f);
            Assert.IsTrue(call.X >= 0f && call.Y >= inset && call.X + call.W <= right - Eps && call.Y + call.H <= height, "inside the screen and off the items");
            Assert.IsTrue(hint.W / scale >= 300f && hint.H / scale >= 100f, "hint " + hint.W / scale + " x " + hint.H / scale);
            Assert.IsTrue(hint.X >= call.X + call.W - Eps && hint.X + hint.W <= right && hint.Y >= inset, "the hint has its own place");
        }

        [Test]
        public void OnTheTwoKnownScreens_ItIsWhereThePlanPutIt()
        {
            var tall = new CallLayout(1080f, 0f, 0f, 536f, 429f);
            Assert.AreEqual((48f, 48f, 464f, 110f), (tall.X, tall.Y, tall.W, tall.H));
            Assert.AreEqual((0f, 158f), (tall.HintLeft, tall.HintBottom));
            var low = new CallLayout(1080f, 0f, 0f, 753f, 208f);
            Assert.AreEqual((48f, 49f, 282f, 110f), (low.X, low.Y, low.W, low.H));
            Assert.AreEqual((306f, 0f), (low.HintLeft, low.HintBottom));
        }
    }
}
