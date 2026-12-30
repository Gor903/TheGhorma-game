using System;

namespace Hidden.Game
{
    // The pieces drawn while he plays with The Ghorma, in the order their sprites are listed: the bent arm, the hand, then the chain.
    public enum ChainPiece { UpperSleeve, LowerSleeve, Palm, Thumb, Finger, Link = Finger + ChainPlay.FingerCount, Node = Link + ChainPlay.NodeCount - 1 }

    // Puts the bent arm, the fingers and the chain on the front view of the body; it stands in for the straight far arm.
    public sealed class ChainRig
    {
        public const int PieceCount = (int)ChainPiece.Node + ChainPlay.NodeCount;
        // Above every body part and everything worn, since the hand is held out in front.
        public const int FirstOrder = FigureRig.PartCount * WearRig.OrdersPerPart;
        public const float UpperLength = 11.5f;
        public const float LowerLength = 8.5f;
        public const float FingerLength = 4.3f;

        // A watch goes over the sleeve and under the hand.
        public const int WristOrder = FirstOrder + 2;

        const int PalmOrder = FirstOrder + 3;
        const int BackOrder = FirstOrder + 4;
        const int FingerOrder = BackOrder + 2 * ChainPlay.NodeCount;
        const int FrontOrder = FingerOrder + ChainPlay.FingerCount + 1;
        // From the far shoulder to where the hand rests, toward the middle and down.
        const float RestX = 3f;
        const float RestY = -9.5f;
        const float ShoulderIn = 0.5f;
        const float HangLength = 19.9f;
        const float WristX = -0.6f;
        const float WristY = 0.2f;
        const float ThumbX = 4.2f;
        const float ThumbY = 1.2f;
        const float ThumbDegrees = 23f;
        // How much nearer to the elbow a watch sits than it does to the shoulder on the straight arm.
        const float WatchUp = 11.5f;
        const float KnuckleY = 1.4f;
        const float LiftUnits = 1.9f;
        const float HeadDegrees = -2.2f;
        const float HeadUpDegrees = 1.5f;
        const float HeadDown = -0.5f;
        const float HeadUp = 0.8f;
        const float RadiansToDegrees = (float)(180.0 / Math.PI);

        static readonly float[] FingerX = { -3.3f, -1.1f, 1.1f, 3.3f };
        static readonly float[] FingerScale = { 0.86f, 1f, 0.95f, 0.74f };

        readonly ChainPlay.Node[] nodes = new ChainPlay.Node[ChainPlay.NodeCount];
        readonly float[] lifts = new float[ChainPlay.FingerCount];

        public readonly PartPlacement[] Places = new PartPlacement[PieceCount];
        public readonly int[] Orders = new int[PieceCount];
        // Where what is worn on that wrist goes, in the frame of the straight arm.
        public PartPlacement Wrist { get; private set; }

        // Also tips the head toward the hand; raise is how far the arm has come up from hanging, 0 to 1.
        public void Solve(float seconds, float raise, PartPlacement[] body)
        {
            float t = seconds % ChainPlay.LoopSeconds;
            PartPlacement arm = body[(int)FigurePart.FarArm];
            float shoulderX = -arm.X + ShoulderIn;
            float shoulderY = arm.Y - ShoulderIn;
            float up = ChainPlay.Ease(raise);
            ChainPlay.Hand(t, out float handX, out float handY);
            float restX = Mix(shoulderX - handX, -arm.X + RestX, up);
            float restY = Mix(shoulderY - HangLength - handY, arm.Y + RestY, up);
            handX += restX;
            handY += restY;

            Sleeves(shoulderX, shoulderY, handX + WristX, handY + WristY);
            Wrist = OnWrist();
            Put(ChainPiece.Palm, handX, handY, 0f, 1f, PalmOrder);
            Put(ChainPiece.Thumb, handX + ThumbX, handY + ThumbY, ThumbDegrees, 1f, FingerOrder);
            ChainPlay.Lift(t, lifts);
            for (int i = 0; i < ChainPlay.FingerCount; i++)
                Put(ChainPiece.Finger + i, handX + FingerX[i], handY + KnuckleY + LiftUnits * lifts[i], 0f, FingerScale[i] * (1f - 0.5f * lifts[i]), FingerOrder + 1 + i);

            ChainPlay.Solve(t, nodes);
            for (int i = 0; i < nodes.Length; i++)
            {
                ChainPlay.Node n = nodes[i];
                Put(ChainPiece.Node + i, restX + n.X, restY + n.Y, n.Degrees, 1f, (n.Front ? FrontOrder : BackOrder) + ChainPlay.NodeCount + i);
                if (i == 0) continue;
                ChainPlay.Node before = nodes[i - 1];
                float dx = n.X - before.X;
                float dy = n.Y - before.Y;
                bool front = n.Front || before.Front;
                Put(ChainPiece.Link + i - 1, restX + before.X, restY + before.Y, (float)Math.Atan2(dx, -dy) * RadiansToDegrees,
                    (float)Math.Sqrt(dx * dx + dy * dy) / ChainPlay.NodeStep, (front ? FrontOrder : BackOrder) + i - 1);
            }

            float toss = ChainPlay.Toss(t);
            body[(int)FigurePart.Head].Rotation += (HeadDegrees + HeadUpDegrees * toss) * up;
            body[(int)FigurePart.Head].Y += (HeadDown + HeadUp * toss) * up;
        }

        // Two bones of fixed length with the elbow kept outside.
        void Sleeves(float x, float y, float wristX, float wristY)
        {
            float dx = wristX - x;
            float dy = wristY - y;
            float reach = (float)Math.Sqrt(dx * dx + dy * dy);
            float bend = (UpperLength * UpperLength + reach * reach - LowerLength * LowerLength) / (2f * UpperLength * reach);
            double upper = Math.Atan2(dy, dx) - Math.Acos(Math.Max(-1f, Math.Min(1f, bend)));
            float elbowX = x + UpperLength * (float)Math.Cos(upper);
            float elbowY = y + UpperLength * (float)Math.Sin(upper);
            Put(ChainPiece.UpperSleeve, x, y, (float)upper * RadiansToDegrees + 90f, 1f, FirstOrder);
            Put(ChainPiece.LowerSleeve, elbowX, elbowY, (float)Math.Atan2(wristY - elbowY, wristX - elbowX) * RadiansToDegrees + 90f, 1f, FirstOrder + 1);
        }

        // The straight arm's art is measured from the shoulder, so it is slid back along the forearm.
        PartPlacement OnWrist()
        {
            PartPlacement sleeve = Places[(int)ChainPiece.LowerSleeve];
            float r = sleeve.Rotation / RadiansToDegrees;
            return new PartPlacement
            {
                X = sleeve.X - WatchUp * (float)Math.Sin(r), Y = sleeve.Y + WatchUp * (float)Math.Cos(r), Rotation = sleeve.Rotation, ScaleX = 1f, ScaleY = 1f,
            };
        }

        // Mirrored here, once, onto the arm on the right of the screen.
        void Put(ChainPiece piece, float x, float y, float rotation, float scaleY, int order)
        {
            Places[(int)piece] = new PartPlacement { X = -x, Y = y, Rotation = -rotation, ScaleX = -1f, ScaleY = scaleY };
            Orders[(int)piece] = order;
        }

        static float Mix(float a, float b, float t) => a + (b - a) * t;
    }
}
