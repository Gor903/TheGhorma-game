using System;
using System.Linq;
using Hidden.Game;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class ChainPlayTests
    {
        const float Frame = 1f / 60f;
        // The end of the chain whips faster than anything else he does, but never jumps.
        const float MaxUnitsPerFrame = 8f;
        static readonly AnimConfig Config = new AnimConfig();

        static ChainPlay.Node[] At(float t)
        {
            var nodes = new ChainPlay.Node[ChainPlay.NodeCount];
            ChainPlay.Solve(t, nodes);
            return nodes;
        }

        static float Distance(ChainPlay.Node a, ChainPlay.Node b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

        static ChainRig Rig(float seconds, float raise, PartPlacement[] body)
        {
            FigureRig.Solve(FigurePose.Neutral, Facing4.Front, Config, body);
            var rig = new ChainRig();
            rig.Solve(seconds, raise, body);
            return rig;
        }

        [Test]
        public void NodeCount_IsDivisibleByThree_AndThePatternsComeOutEven()
        {
            Assert.AreEqual(0, ChainPlay.NodeCount % 3);
            Assert.AreEqual(0, ChainPlay.NodeCount % ChainPlay.PatternCount);
        }

        [Test]
        public void TheChain_IsNeverStretched()
        {
            for (float t = 0f; t < ChainPlay.LoopSeconds; t += Frame)
            {
                ChainPlay.Node[] nodes = At(t);
                for (int i = 1; i < nodes.Length; i++)
                    Assert.LessOrEqual(Distance(nodes[i], nodes[i - 1]), ChainPlay.NodeStep + 0.01f, "between " + (i - 1) + " and " + i + " at " + t);
            }
        }

        [Test]
        public void TheLoop_HasNoJumps_AndClosesOnItself()
        {
            ChainPlay.Node[] before = At(0f);
            int frames = (int)Math.Round(ChainPlay.LoopSeconds / Frame);
            for (int f = 1; f <= frames; f++)
            {
                ChainPlay.Node[] now = At(f == frames ? 0f : f * Frame);
                for (int i = 0; i < now.Length; i++) Assert.LessOrEqual(Distance(now[i], before[i]), MaxUnitsPerFrame, "node " + i + " at frame " + f);
                before = now;
            }
        }

        [Test]
        public void TheTrick_GoesUpAndDown_AndChangesFingers()
        {
            var frames = Enumerable.Range(0, (int)(ChainPlay.LoopSeconds / Frame)).Select(f => f * Frame).ToArray();
            Assert.Greater(frames.Max(t => At(t).Max(n => n.Y)), 15f, "thrown up");
            Assert.Less(frames.Min(t => At(t).Min(n => n.Y)), -25f, "hanging at full length");

            var lifts = new float[ChainPlay.FingerCount];
            var highest = new float[ChainPlay.FingerCount];
            foreach (float t in frames)
            {
                ChainPlay.Lift(t, lifts);
                for (int i = 0; i < lifts.Length; i++) highest[i] = Math.Max(highest[i], lifts[i]);
            }
            Assert.IsTrue(highest.All(h => h > 0.25f), "every finger takes part");
        }

        [Test]
        public void TheHand_IsOnTheRightOfTheScreen_AndMeetsTheArm()
        {
            var body = new PartPlacement[FigureRig.PartCount];
            for (float t = 0f; t < ChainPlay.LoopSeconds; t += Frame)
            {
                ChainRig rig = Rig(t, 1f, body);
                PartPlacement lower = rig.Places[(int)ChainPiece.LowerSleeve];
                PartPlacement palm = rig.Places[(int)ChainPiece.Palm];
                float r = lower.Rotation * (float)Math.PI / 180f;
                float wristX = lower.X + ChainRig.LowerLength * (float)Math.Sin(r);
                float wristY = lower.Y - ChainRig.LowerLength * (float)Math.Cos(r);
                Assert.Greater(palm.X, 0f);
                Assert.Less(Math.Abs(wristX - palm.X) + Math.Abs(wristY - palm.Y), 1.5f, "the forearm ends in the hand at " + t);
            }
        }

        [Test]
        public void BeforeTheArmComesUp_TheHandIsWhereItHung()
        {
            var body = new PartPlacement[FigureRig.PartCount];
            PartPlacement down = Rig(0f, 0f, body).Places[(int)ChainPiece.Palm];
            PartPlacement up = Rig(0f, 1f, body).Places[(int)ChainPiece.Palm];

            Assert.AreEqual(body[(int)FigurePart.FarArm].Y - 20f, down.Y, 1f);
            Assert.Greater(up.Y, down.Y + 5f);
        }

        [Test]
        public void EveryPiece_HasItsOwnOrder_AboveTheBody()
        {
            ChainRig rig = Rig(3.3f, 1f, new PartPlacement[FigureRig.PartCount]);
            CollectionAssert.AllItemsAreUnique(rig.Orders);
            Assert.GreaterOrEqual(rig.Orders.Min(), FigureRig.PartCount * WearRig.OrdersPerPart);
        }

        [Test]
        public void AWatch_StaysOnTheForearm()
        {
            // The middle of the watch on the straight arm's art.
            const float watchY = 16.7f;
            ChainRig rig = Rig(2.2f, 1f, new PartPlacement[FigureRig.PartCount]);
            PartPlacement sleeve = rig.Places[(int)ChainPiece.LowerSleeve];
            float r = rig.Wrist.Rotation * (float)Math.PI / 180f;
            float x = rig.Wrist.X + watchY * (float)Math.Sin(r) - sleeve.X;
            float y = rig.Wrist.Y - watchY * (float)Math.Cos(r) - sleeve.Y;

            float fromElbow = (float)Math.Sqrt(x * x + y * y);
            Assert.Greater(fromElbow, 2f);
            Assert.Less(fromElbow, ChainRig.LowerLength);
            CollectionAssert.DoesNotContain(rig.Orders, ChainRig.WristOrder);
        }

        static FigureAnimator Standing(bool chain, float seconds)
        {
            var a = new FigureAnimator(Config, false) { HasChain = chain };
            for (float t = 0f; t < seconds; t += Frame) a.Tick(FigureClip.Idle, 0f, 0f, 0f, Frame);
            return a;
        }

        [Test]
        public void StandingStill_WithTheChain_PlaysFacingTheViewer()
        {
            FigureAnimator a = Standing(true, 10f);
            Assert.IsTrue(a.Plays);
            Assert.AreEqual(Facing4.Front, a.Facing);
            Assert.AreEqual(0, a.Pose.HeadTurn, "he watches his hand");
        }

        [Test]
        public void WithoutTheChain_OrBeforeTheWait_HeJustStands()
        {
            Assert.IsFalse(Standing(false, 10f).Plays);
            Assert.IsFalse(Standing(true, Config.chainWaitSeconds / 2f).Plays);
        }

        [Test]
        public void MovingOrUsingAnItem_StopsThePlaying()
        {
            FigureAnimator walks = Standing(true, 2f);
            walks.Tick(FigureClip.Walk, 0f, 0.1f, 0f, Frame);
            Assert.IsFalse(walks.Plays);

            FigureAnimator aims = Standing(true, 2f);
            aims.Arm.Start(ItemGesture.Aim);
            aims.Tick(FigureClip.Idle, 0f, 0f, 0f, Frame);
            Assert.IsFalse(aims.Plays);
        }
    }
}
