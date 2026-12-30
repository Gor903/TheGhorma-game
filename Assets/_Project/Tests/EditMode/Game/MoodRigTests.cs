using System;
using System.Linq;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;

namespace Hidden.Tests.Game
{
    public class MoodRigTests
    {
        const float Eps = 1e-2f;
        const float ShoulderX = 12f;
        const float Reach = 22.2f;
        const int MostTrust = 5;
        const int Frames = 120;
        static readonly AnimConfig Anim = new AnimConfig();
        static readonly PrisonViewConfig Look = new PrisonViewConfig();

        static PartPlacement[] Standing()
        {
            var body = new PartPlacement[FigureRig.PartCount];
            FigureRig.Solve(FigurePicture.Pose, Facing4.Front, Anim, body);
            return body;
        }

        static MoodRig Solve(in MoodPose pose, PartPlacement[] body = null, bool art = true)
        {
            var rig = new MoodRig();
            rig.Solve(pose, body ?? Standing(), art, 0f);
            return rig;
        }

        static MoodPose Hands(float leftX, float leftY, float rightX, float rightY) =>
            new MoodPose { LeftX = leftX, LeftY = leftY, RightX = rightX, RightY = rightY, Arms = true };

        static PartPlacement At(MoodRig rig, MoodPiece piece) => rig.Places[(int)piece];

        // The sprite of a hand is drawn an arm's length below its pivot.
        static (float X, float Y) Hand(MoodRig rig, MoodPiece piece) => Below(At(rig, piece), MoodRig.HandUnits);

        static (float X, float Y) Below(PartPlacement p, float units)
        {
            double r = p.Rotation * Math.PI / 180.0;
            return (p.X + units * (float)Math.Sin(r), p.Y - units * (float)Math.Cos(r));
        }

        static float Distance((float X, float Y) a, (float X, float Y) b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

        static (float X, float Y) Point(PartPlacement p) => (p.X, p.Y);

        static void AssertArm(MoodRig rig, MoodPiece upper, MoodPiece lower, MoodPiece hand, string what)
        {
            Assert.AreEqual(MoodRig.BoneLength, Distance(Point(At(rig, upper)), Point(At(rig, lower))), Eps, what + " shoulder to elbow");
            Assert.AreEqual(MoodRig.BoneLength, Distance(Point(At(rig, lower)), Hand(rig, hand)), Eps, what + " elbow to hand");
            Assert.AreEqual(0f, Distance(Below(At(rig, upper), MoodRig.BoneLength), Point(At(rig, lower))), 2f * Eps, what + " the sleeve ends in the elbow");
            Assert.AreEqual(0f, Distance(Below(At(rig, lower), MoodRig.BoneLength), Hand(rig, hand)), 2f * Eps, what + " the sleeve ends in the hand");
        }

        [Test]
        public void TheElbowIsOneBoneFromBothEnds()
        {
            for (int trust = 0; trust <= MostTrust; trust++)
                foreach (MoodPose pose in new[] { MoodPlay.Rest(trust), MoodPlay.Of(trust, Look.waveSeconds / 2f, Look) })
                {
                    MoodRig rig = Solve(pose);
                    AssertArm(rig, MoodPiece.LeftUpper, MoodPiece.LeftLower, MoodPiece.LeftHand, trust + " left");
                    AssertArm(rig, MoodPiece.RightUpper, MoodPiece.RightLower, MoodPiece.RightHand, trust + " right");
                }
        }

        [Test]
        public void AHandOutOfReach_StopsAtFullStretch()
        {
            MoodRig rig = Solve(Hands(-60f, 90f, 60f, 40f));
            Assert.AreEqual(Reach, Distance(Point(At(rig, MoodPiece.LeftUpper)), Hand(rig, MoodPiece.LeftHand)), Eps);
            Assert.AreEqual(Reach, Distance(Point(At(rig, MoodPiece.RightUpper)), Hand(rig, MoodPiece.RightHand)), Eps);
        }

        // A hand near the shoulder leaves the elbow nowhere to go when it changes sides, and the sleeve must not stick out past the hand.
        [Test]
        public void ASleeve_NeverPassesItsHand()
        {
            MoodPose low = MoodPlay.Rest(4), high = MoodPlay.Of(4, Look.waveSeconds / 2f, Look);
            for (float u = 0f; u <= 1f; u += 0.02f)
            {
                MoodRig rig = Solve(MoodPose.Lerp(low, high, u));
                PartPlacement lower = At(rig, MoodPiece.RightLower);
                Assert.AreEqual(0f, Distance(Below(lower, MoodRig.BoneLength * lower.ScaleY), Hand(rig, MoodPiece.RightHand)), Eps, "at " + u);
            }
        }

        // The elbows hang below the arms and to their own sides, as in the concept.
        [Test]
        public void CrossedArms_ElbowsPointOut()
        {
            MoodRig rig = Solve(MoodPlay.Rest(0));
            PartPlacement left = At(rig, MoodPiece.LeftLower), right = At(rig, MoodPiece.RightLower);
            Assert.That(left.X, Is.InRange(-ShoulderX, -1f));
            Assert.That(right.X, Is.InRange(1f, ShoulderX));
            Assert.Less(left.Y, (At(rig, MoodPiece.LeftUpper).Y + Hand(rig, MoodPiece.LeftHand).Y) / 2f);
            Assert.Less(right.Y, (At(rig, MoodPiece.RightUpper).Y + Hand(rig, MoodPiece.RightHand).Y) / 2f);
        }

        [Test]
        public void HangingArms_ElbowsPointOut()
        {
            MoodRig rig = Solve(MoodPlay.Rest(3));
            Assert.Less(At(rig, MoodPiece.LeftLower).X, -ShoulderX);
            Assert.Greater(At(rig, MoodPiece.RightLower).X, ShoulderX);
        }

        [Test]
        public void TheFace_FollowsATurnedAndMirroredHead()
        {
            MoodPose pose = MoodPlay.Rest(0);
            pose.LookX = 1f;
            PartPlacement[] body = Standing();
            PartPlacement straight = At(Solve(pose, body), MoodPiece.RightBrow);
            PartPlacement head = body[(int)FigurePart.Head];
            float x = straight.X - head.X, y = straight.Y - head.Y;

            body = Standing();
            body[(int)FigurePart.Head].Rotation = 90f;
            PartPlacement turned = At(Solve(pose, body), MoodPiece.RightBrow);
            Assert.AreEqual(head.X - y, turned.X, Eps);
            Assert.AreEqual(head.Y + x, turned.Y, Eps);
            Assert.AreEqual(straight.Rotation + 90f, turned.Rotation, Eps);

            body = Standing();
            body[(int)FigurePart.Head].ScaleX = -1f;
            PartPlacement mirrored = At(Solve(pose, body), MoodPiece.RightBrow);
            Assert.AreEqual(head.X - x, mirrored.X, Eps);
            Assert.AreEqual(head.Y + y, mirrored.Y, Eps);
            Assert.AreEqual(-straight.Rotation, mirrored.Rotation, Eps);
            Assert.AreEqual(-1f, mirrored.ScaleX, Eps);
        }

        [Test]
        public void AngryBrows_FallToTheMiddle()
        {
            MoodRig angry = Solve(MoodPlay.Rest(0));
            Assert.IsTrue(angry.Brows);
            Assert.Greater(At(angry, MoodPiece.RightBrow).Rotation, 0f, "its outer end is up");
            Assert.Less(At(angry, MoodPiece.LeftBrow).Rotation, 0f);
            Assert.Less(At(angry, MoodPiece.LeftBrow).X, At(angry, MoodPiece.RightBrow).X);

            Assert.Less(At(Solve(MoodPlay.Rest(5)), MoodPiece.RightBrow).Rotation, 0f, "a glad brow leans the other way");
            Assert.IsFalse(Solve(Hands(-14f, 31f, 14f, 31f)).Brows, "a calm face has none");
        }

        // At full strength a small raise reads as a frown.
        [Test]
        public void AGladBrow_IsFaint()
        {
            Assert.AreEqual(1f, Solve(MoodPlay.Rest(0)).BrowAlpha, Eps);
            float easy = Solve(MoodPlay.Rest(3)).BrowAlpha, glad = Solve(MoodPlay.Rest(5)).BrowAlpha;
            Assert.That(easy, Is.InRange(0.05f, 0.2f));
            Assert.That(glad, Is.InRange(easy, 0.5f));
        }

        // The body stands on soles, so arms measured from the floor would leave his number peeping out over them.
        [Test]
        public void TheArms_StandOnTheSolesToo()
        {
            MoodPose pose = MoodPlay.Rest(3);
            MoodRig rig = Solve(pose);
            Assert.AreEqual(pose.RightX, Hand(rig, MoodPiece.RightHand).X, Eps);
            Assert.AreEqual(pose.RightY + FigureRig.SoleHeight, Hand(rig, MoodPiece.RightHand).Y, Eps);
            Assert.AreEqual(Standing()[(int)FigurePart.NearArm].Y - 0.5f, At(rig, MoodPiece.LeftUpper).Y, Eps);
        }

        [Test]
        public void TheMouth_SaysWhatHeFeels()
        {
            MouthKind Kind(float smile, float open) => Solve(new MoodPose { Smile = smile, Open = open }).Mouth;
            Assert.AreEqual(MouthKind.Frown, Kind(-0.9f, 0f));
            Assert.AreEqual(MouthKind.Flat, Kind(0f, 0f));
            Assert.AreEqual(MouthKind.Smile, Kind(0.9f, 0f));
            Assert.AreEqual(MouthKind.Open, Kind(-0.9f, 0.9f));
            Assert.AreEqual(MouthKind.Grin, Kind(1f, 0.55f), "a glad shout shows the teeth");
        }

        [Test]
        public void SittingShoes_StayOnTheLegs()
        {
            MoodPose pose = Hands(-19f, 32f, 19f, 32f);
            pose.Sit = 1f;
            pose.Lift = -25f;
            pose.Roll = 4f;
            PartPlacement[] body = Standing();
            Solve(pose, body, false);
            foreach ((FigurePart leg, FigurePart shoe) in new[] { (FigurePart.NearLeg, FigurePart.NearShoe), (FigurePart.FarLeg, FigurePart.FarShoe) })
            {
                PartPlacement l = body[(int)leg], s = body[(int)shoe];
                Assert.AreEqual(0f, Distance(Below(l, FigureRig.FootLength), Point(s)), Eps, shoe.ToString());
                Assert.AreEqual(l.Rotation, s.Rotation, Eps, shoe.ToString());
            }
            Assert.Less(body[(int)FigurePart.NearShoe].X, body[(int)FigurePart.NearLeg].X, "the legs are spread");
            Assert.Greater(body[(int)FigurePart.FarShoe].X, body[(int)FigurePart.FarLeg].X);
        }

        [Test]
        public void ALean_TurnsTheTopAndLeavesTheLegs()
        {
            MoodPose pose = MoodPlay.Rest(3);
            PartPlacement[] straight = Standing(), leant = Standing();
            MoodRig before = Solve(pose, straight);
            pose.Lean = 16f;
            MoodRig after = Solve(pose, leant);

            Assert.Greater(leant[(int)FigurePart.Head].X, 5f, "to the right of the screen");
            Assert.AreEqual(straight[(int)FigurePart.NearLeg].X, leant[(int)FigurePart.NearLeg].X, Eps);
            Assert.AreEqual(0f, leant[(int)FigurePart.NearLeg].Rotation, Eps);
            Assert.AreEqual(Distance(Point(straight[(int)FigurePart.Head]), Hand(before, MoodPiece.RightHand)),
                Distance(Point(leant[(int)FigurePart.Head]), Hand(after, MoodPiece.RightHand)), Eps, "the arms go with the body");
        }

        [Test]
        public void AStraightArmRaised_StaysAtHisShoulder()
        {
            foreach (float up in new[] { 30.6f, 53f, 70f })
            {
                PartPlacement[] body = Standing();
                new MoodRig().Solve(Hands(-30f, up, 30f, up), body, false, 0f);
                // The middle of the sleeve's round end is what must lie on the shoulder.
                Assert.That(Below(body[(int)FigurePart.NearArm], MoodRig.SleeveRadius).X, Is.InRange(-11f, -9f), "left at " + up);
                Assert.That(Below(body[(int)FigurePart.FarArm], MoodRig.SleeveRadius).X, Is.InRange(9f, 11f), "right at " + up);
            }
            PartPlacement[] hanging = Standing(), before = Standing();
            new MoodRig().Solve(Hands(before[(int)FigurePart.NearArm].X, 20f, before[(int)FigurePart.FarArm].X, 20f), hanging, false, 0f);
            Assert.AreEqual(before[(int)FigurePart.NearArm].X, hanging[(int)FigurePart.NearArm].X, Eps, "an arm hanging down is where it always was");
        }

        [Test]
        public void ThePieces_GoOverTheHeadInTheirOrder()
        {
            var rig = new MoodRig();
            int head = Array.IndexOf(FigureRig.DrawOrder(Facing4.Front), FigurePart.Head) * WearRig.OrdersPerPart;
            Assert.Greater(rig.Orders[0], head);
            CollectionAssert.IsOrdered(rig.Orders);
            CollectionAssert.AllItemsAreUnique(rig.Orders.Skip((int)MoodPiece.LeftUpperLine));
        }

        [Test]
        public void Solve_DoesNotAllocate()
        {
            var rig = new MoodRig();
            PartPlacement[] body = Standing();
            long allocations = Allocations.During(() =>
            {
                for (int i = 0; i < Frames; i++)
                {
                    FigureRig.Solve(FigurePicture.Pose, Facing4.Front, Anim, body);
                    rig.Solve(MoodPlay.Of(i % (MostTrust + 1), i * 0.05f, Look), body, true, 0f);
                }
            });
            Assert.AreEqual(0L, allocations);
        }
    }
}
