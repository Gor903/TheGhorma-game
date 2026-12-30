using System;

namespace Hidden.Game
{
    // The pieces a mood is drawn with, in the order they are painted: the face, then one bent arm over the other.
    public enum MoodPiece
    {
        Eyes, LeftBrow, RightBrow, Mouth, LeftUpperLine, LeftLowerLine, LeftUpper, LeftLower, LeftHand, RightUpperLine, RightLowerLine, RightUpper, RightLower, RightHand,
    }

    // A grin is an open mouth that shows the teeth.
    public enum MouthKind { Smile, Grin, Flat, Frown, Open }

    // Puts a feeling on the front view of the body: leans and lifts it, lays a face on the head, and bends the arms in place of the straight ones.
    public sealed class MoodRig
    {
        public const int PieceCount = (int)MoodPiece.RightHand + 1;
        public const float BoneLength = 11.25f;
        // From the pivot of an arm, and of the hand worn on it, down to the middle of the hand.
        public const float HandUnits = 22f;
        // Half a straight sleeve's width, which is also its round end.
        public const float SleeveRadius = 3.5f;

        // Seen from the front the head is the last of the body's parts.
        const int HeadOrder = (FigureRig.PartCount - 1) * WearRig.OrdersPerPart;
        const float ShoulderX = 12f;
        const float ShoulderDown = 0.5f;
        // Just short of two bones, so an elbow never quite straightens.
        const float Reach = 22.2f;
        // How far a straight arm's shoulder moves in when it is raised, and how soon, or it would hang in the air beside him.
        const float ShoulderIn = 3f;
        const float ShoulderHaste = 2f;
        const float NearestHand = 0.5f;
        const float ElbowFirmness = 5f;
        const float ElbowDrop = 0.8f;
        const float SitDegrees = 62f;
        const float WaistY = 30f;
        const float EyeX = 4f;
        const float BrowY = 10.2f;
        const float BrowDegrees = 27.7f;
        const float SmallestBrow = 0.08f;
        const float BrowStrength = 1.3f;
        const float MouthY = 1.9f;
        const float MouthFollows = 0.95f;
        const float LookAcross = 1.6f;
        const float LookDown = 1.2f;
        const float OpenMouth = 0.08f;
        const float BarelyOpen = 0.2f;
        const float FrownBelow = -0.3f;
        const float SmileFrom = 0.2f;
        const float GrinFrom = 0.3f;
        const float FaintestSmile = 0.35f;
        const float RadiansToDegrees = (float)(180.0 / Math.PI);

        public readonly PartPlacement[] Places = new PartPlacement[PieceCount];
        public readonly int[] Orders = new int[PieceCount];

        public MouthKind Mouth { get; private set; }

        // A calm face has none.
        public bool Brows => BrowAlpha > 0f;

        // A small feeling barely shows on them, or a glad man would look stern.
        public float BrowAlpha { get; private set; }

        public MoodRig()
        {
            Orders[(int)MoodPiece.Eyes] = HeadOrder + 1;
            Orders[(int)MoodPiece.LeftBrow] = Orders[(int)MoodPiece.RightBrow] = HeadOrder + 2;
            Orders[(int)MoodPiece.Mouth] = HeadOrder + 3;
            for (int i = (int)MoodPiece.LeftUpperLine; i < PieceCount; i++) Orders[i] = ChainRig.FirstOrder + i - (int)MoodPiece.LeftUpperLine;
        }

        // While a mood bends the arms, the straight ones and all they wear are put away.
        public static bool Replaces(FigurePart part) => part == FigurePart.NearArm || part == FigurePart.FarArm;

        // Whether a piece is seen in the pose last solved.
        public bool Draws(MoodPiece piece, in MoodPose p)
        {
            if (piece >= MoodPiece.LeftUpperLine) return p.Arms;
            return Brows || piece != MoodPiece.LeftBrow && piece != MoodPiece.RightBrow;
        }

        // Moves the body as well as the pieces; without art of his own a man only aims his straight arms.
        public void Solve(in MoodPose p, PartPlacement[] body, bool art, float browUp)
        {
            float leftY = p.LeftY + FigureRig.SoleHeight;
            float rightY = p.RightY + FigureRig.SoleHeight;
            bool bent = p.Arms && art;
            if (bent)
            {
                Bend(MoodPiece.LeftUpperLine, -1f, body[(int)FigurePart.NearArm].Y, p.LeftX, leftY);
                Bend(MoodPiece.RightUpperLine, 1f, body[(int)FigurePart.FarArm].Y, p.RightX, rightY);
            }
            else if (p.Arms)
            {
                Aim(ref body[(int)FigurePart.NearArm], p.LeftX, leftY);
                Aim(ref body[(int)FigurePart.FarArm], p.RightX, rightY);
            }

            Seat(body, FigurePart.NearLeg, FigurePart.NearShoe, -SitDegrees * p.Sit);
            Seat(body, FigurePart.FarLeg, FigurePart.FarShoe, SitDegrees * p.Sit);

            for (int i = 0; i < body.Length; i++)
                if (IsUpper((FigurePart)i)) Turn(ref body[i], -p.Lean);
            body[(int)FigurePart.Head].Rotation -= p.Tilt;
            for (int i = 0; i < body.Length; i++) Settle(ref body[i], p);
            if (!art) return;

            if (bent)
                for (int i = (int)MoodPiece.LeftUpperLine; i < PieceCount; i++)
                {
                    Turn(ref Places[i], -p.Lean);
                    Settle(ref Places[i], p);
                }
            Face(p, body[(int)FigurePart.Head], browUp);
        }

        static bool IsUpper(FigurePart part) => part == FigurePart.Torso || part == FigurePart.Head || part == FigurePart.Lens || Replaces(part);

        static void Aim(ref PartPlacement arm, float handX, float handY)
        {
            float dx = handX - arm.X;
            float dy = handY - arm.Y;
            float length = Math.Max(NearestHand, (float)Math.Sqrt(dx * dx + dy * dy));
            float raised = dy >= 0f ? 1f : Math.Min(1f, ShoulderHaste * Math.Abs(dx) / length);
            arm.X -= Math.Sign(arm.X) * ShoulderIn * raised + SleeveRadius * dx / length;
            arm.Y -= SleeveRadius + SleeveRadius * dy / length;
            arm.Rotation = Degrees(dx, dy);
            arm.ScaleY = 1f;
        }

        // Two equal bones; side is -1 for the arm on the left of the screen, and the elbow keeps to that side and down.
        void Bend(MoodPiece first, float side, float armY, float handX, float handY)
        {
            float x = side * ShoulderX;
            float y = armY - ShoulderDown;
            float dx = handX - x;
            float dy = handY - y;
            float length = Math.Max(NearestHand, (float)Math.Sqrt(dx * dx + dy * dy));
            float reach = Math.Min(Reach, length);
            dx /= length;
            dy /= length;
            handX = x + dx * reach;
            handY = y + dy * reach;
            float bend = (float)Math.Sqrt(Math.Max(0f, BoneLength * BoneLength - reach * reach / 4f)) * (float)Math.Tanh(ElbowFirmness * (dy * side + ElbowDrop * dx));
            float elbowX = (x + handX) / 2f + dy * bend;
            float elbowY = (y + handY) / 2f - dx * bend;

            PartPlacement upper = Bone(x, y, elbowX, elbowY);
            PartPlacement lower = Bone(elbowX, elbowY, handX, handY);
            int i = (int)first;
            Places[i] = upper;
            Places[i + 1] = lower;
            Places[i + 2] = upper;
            Places[i + 3] = lower;
            Places[i + 4] = new PartPlacement { X = handX, Y = handY + HandUnits, ScaleX = 1f, ScaleY = 1f };
        }

        // While an elbow changes sides the bones shorten, or the sleeve would stick out past the hand.
        static PartPlacement Bone(float x, float y, float toX, float toY)
        {
            float dx = toX - x;
            float dy = toY - y;
            return new PartPlacement { X = x, Y = y, Rotation = Degrees(dx, dy), ScaleX = 1f, ScaleY = (float)Math.Sqrt(dx * dx + dy * dy) / BoneLength };
        }

        static void Seat(PartPlacement[] body, FigurePart leg, FigurePart shoe, float degrees)
        {
            if (degrees == 0f) return;
            PartPlacement l = body[(int)leg];
            l.Rotation += degrees;
            float r = l.Rotation / RadiansToDegrees;
            float reach = FigureRig.FootLength * l.ScaleY;
            body[(int)leg] = l;
            body[(int)shoe].X = l.X + reach * (float)Math.Sin(r);
            body[(int)shoe].Y = l.Y - reach * (float)Math.Cos(r);
            body[(int)shoe].Rotation = l.Rotation;
        }

        static void Settle(ref PartPlacement part, in MoodPose p)
        {
            Turn(ref part, -p.Roll);
            part.X += p.Shake;
            part.Y += p.Lift;
        }

        // About the waist, counter-clockwise.
        static void Turn(ref PartPlacement p, float degrees)
        {
            if (degrees == 0f) return;
            float r = degrees / RadiansToDegrees;
            float c = (float)Math.Cos(r);
            float s = (float)Math.Sin(r);
            float x = p.X;
            float y = p.Y - WaistY;
            p.X = x * c - y * s;
            p.Y = x * s + y * c + WaistY;
            p.Rotation += degrees;
        }

        void Face(in MoodPose p, in PartPlacement head, float browUp)
        {
            float lookX = LookAcross * p.LookX;
            float lookY = -LookDown * p.LookY;
            float brow = Math.Abs(p.Brow);
            BrowAlpha = brow > SmallestBrow ? Math.Min(1f, brow * BrowStrength) : 0f;
            OnHead(MoodPiece.Eyes, head, lookX, lookY, 0f, 1f);
            OnHead(MoodPiece.LeftBrow, head, -EyeX + lookX, BrowY + lookY + browUp, -BrowDegrees * p.Brow, 1f);
            OnHead(MoodPiece.RightBrow, head, EyeX + lookX, BrowY + lookY + browUp, BrowDegrees * p.Brow, 1f);

            float tall;
            if (p.Open > OpenMouth)
            {
                Mouth = p.Smile > GrinFrom ? MouthKind.Grin : MouthKind.Open;
                tall = BarelyOpen + (1f - BarelyOpen) * p.Open;
            }
            else
            {
                Mouth = p.Smile <= FrownBelow ? MouthKind.Frown : p.Smile < SmileFrom ? MouthKind.Flat : MouthKind.Smile;
                tall = Mouth == MouthKind.Flat ? 1f : Math.Min(1f, Math.Max(FaintestSmile, Math.Abs(p.Smile)));
            }
            OnHead(MoodPiece.Mouth, head, MouthFollows * lookX, MouthY + lookY, 0f, tall);
        }

        // From a point of the drawing of the head, which may be turned and mirrored.
        void OnHead(MoodPiece piece, in PartPlacement head, float x, float y, float rotation, float scaleY)
        {
            float r = head.Rotation / RadiansToDegrees;
            float c = (float)Math.Cos(r);
            float s = (float)Math.Sin(r);
            x *= head.ScaleX;
            y *= head.ScaleY;
            Places[(int)piece] = new PartPlacement
            {
                X = head.X + x * c - y * s, Y = head.Y + x * s + y * c, Rotation = head.Rotation + head.ScaleX * rotation,
                ScaleX = head.ScaleX, ScaleY = head.ScaleY * scaleY,
            };
        }

        // The turn of a limb, which is drawn hanging straight down, toward a point.
        static float Degrees(float dx, float dy) => (float)Math.Atan2(dx, -dy) * RadiansToDegrees;
    }
}
