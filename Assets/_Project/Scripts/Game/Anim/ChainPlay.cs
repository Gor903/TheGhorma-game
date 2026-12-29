using System;

namespace Hidden.Game
{
    // How the hand and The Ghorma move through one loop: written as keys rather than physics, so every phone plays the same trick and it closes on itself.
    // Lengths are art units from the hand's resting place, y up, with the hand on the left; the rig mirrors them onto the prisoner's left hand.
    public static class ChainPlay
    {
        public const int NodeCount = 12;
        public const int PatternCount = 3;
        public const int FingerCount = 4;
        public const float NodeStep = 2.45f;
        public const float LoopSeconds = 9.6f;

        const float Length = (NodeCount - 1) * NodeStep;
        const float Middle = Length / 2f;
        // He holds the first node just past its middle when the whole chain hangs.
        const float End = 0.25f;
        const float GapWidth = 2.2f;
        const float GripUp = 0.6f;
        // Every node follows the one before it a little later, which is what makes it whip.
        const float LagPerUnit = 0.012f;
        const float DrapeDegrees = 158f;
        const float DrapeStart = 0.3f;
        const float DrapeUnits = 6.2f;
        const float SwayDegrees = 3.2f;
        const int SwaysPerLoop = 8;
        const float SwayUnits = 8f;
        const float DragDegrees = 0.75f;
        const float DragUnits = 5f;
        const float DragSeconds = 0.04f;
        const float TossStart = 8f;
        const float TossEnd = 8.62f;
        const float TossUnits = 11f;
        const float TossAside = 7f;
        const float ShakeHertz = 7f;
        const float ShakeX = 1.5f;
        const float ShakeY = 0.8f;
        const float SpinStart = 5.8f;
        const float SpinEnd = 6.95f;
        const float SpinCircle = 0.9f;
        const float FlipDip = 1.6f;
        const float FlipSeconds = 0.5f;
        const int WalkSpans = 3;
        const float TwoPi = (float)(2.0 * Math.PI);

        // Which side of the fingers the short half lies on: 0 the right, 1 the left.
        static readonly Track Side = new Track(0f, 0f, 0.8f, 0f, 1.18f, 1f, 1.42f, 1f, 1.8f, 0f, 2f, 0f, 2.36f, 1f, 2.55f, 1f, 2.92f, 0f, 3.15f, 0f, 3.5f, 1f,
            3.7f, 1f, 4.05f, 0f, 4.25f, 0f, 4.6f, 1f, 4.8f, 1f, 5.15f, 0f);
        // Which gap between two fingers holds it.
        static readonly Track Gap = new Track(0f, 0f, 3.15f, 0f, 3.45f, 1f, 3.7f, 1f, 4f, 2f, 4.25f, 2f, 4.55f, 1f, 4.8f, 1f, 5.1f, 0f);
        // How far along the chain the fingers are.
        static readonly Track Grip = new Track(0f, Middle, 5.25f, Middle, 5.7f, End, 8f, End, 8.5f, Middle);
        static readonly Track Spin = new Track(0f, 0f, SpinStart, 0f, SpinEnd, 720f, TossStart, 720f, 8.55f, 1080f);
        static readonly Track Throw = new Track(0f, 0f, 7.72f, 0f, 7.92f, -3.6f, 8.06f, 3.2f, 8.35f, 0.6f, 8.6f, 0.8f, 8.72f, -2.2f, 9f, 0.3f, 9.2f, 0f);

        static readonly float[] Flips = { 0.8f, 1.42f, 2f, 2.55f, 3.15f, 3.7f, 4.25f, 4.8f };
        // When the chain passes under a finger: start, end, finger.
        static readonly float[] Passes = { 3.15f, 3.45f, 1f, 3.7f, 4f, 2f, 4.25f, 4.55f, 2f, 4.8f, 5.1f, 1f };

        public struct Node
        {
            public float X;
            public float Y;
            // Degrees counter-clockwise from hanging straight down.
            public float Degrees;
            // In front of the fingers instead of behind them.
            public bool Front;
        }

        public static void Hand(float t, out float x, out float y)
        {
            x = HandX(t);
            y = Throw.At(t) + 0.35f * Sin(TwoPi * t / LoopSeconds * 3f);
            foreach (float flip in Flips)
            {
                float q = (t - flip + 0.1f) / FlipSeconds;
                if (q > 0f && q < 1f) y -= FlipDip * Sin(q * TwoPi) * (1f - 0.4f * q);
            }
            y -= SpinCircle * Circling(t) * Cos(Radians(Spin.At(t + 0.05f)) + 1.2f);
            y += ShakeY * Shaking(t) * Sin(t * TwoPi * ShakeHertz + 1f);
        }

        static float HandX(float t) => SpinCircle * Circling(t) * Sin(Radians(Spin.At(t + 0.05f)) + 1.2f) + ShakeX * Shaking(t) * Sin(t * TwoPi * ShakeHertz);

        static float Circling(float t) => t <= SpinStart || t >= SpinEnd ? 0f : Ease((t - SpinStart) / 0.15f) * (1f - Ease((t - 6.75f) / 0.2f));

        static float Shaking(float t) => Ease((t - 7.05f) / 0.12f) * (1f - Ease((t - 7.65f) / 0.15f));

        // How high the thrown chain is, 0 in the hand to 1 at the top.
        public static float Toss(float t)
        {
            float a = Air(t);
            return 4f * a * (1f - a);
        }

        // How far each finger is raised, 0 to 1.
        public static void Lift(float t, float[] into)
        {
            for (int i = 0; i < FingerCount; i++) into[i] = 0f;
            for (int i = 0; i < Passes.Length; i += WalkSpans)
            {
                float q = (t - Passes[i] + 0.08f) / (Passes[i + 1] - Passes[i] + 0.16f);
                if (q > 0f && q < 1f) into[(int)Passes[i + 2]] += Sin(q * TwoPi / 2f);
            }
            into[2] += 0.45f * Hump((t - 0.3f) / 0.3f);
            into[3] += 0.45f * Hump((t - 0.15f) / 0.3f);
            // Open for the throw and the catch.
            float open = Ease((t - 7.95f) / 0.1f) * (1f - Ease((t - 8.55f) / 0.08f));
            for (int i = 0; i < FingerCount; i++) into[i] = Math.Max(into[i], open * (i < 2 ? 0.55f : 0.3f));
        }

        // The nodes measured from the hand's resting place.
        public static void Solve(float t, Node[] into)
        {
            Hand(t, out float handX, out float handY);
            float grip = Grip.At(t);
            float x = handX - GapWidth + GapWidth * Gap.At(t);
            float y = handY + GripUp;
            float air = Air(t);
            if (air > 0f && air < 1f)
            {
                Hand(TossStart, out _, out float thrownFrom);
                float toss = Toss(t);
                y = GripUp + thrownFrom + (handY - thrownFrom) * air + toss * TossUnits;
                x -= toss * TossAside;
            }

            int first = (int)Math.Ceiling(grip / NodeStep);
            Follow(t, grip, x, y, first - 1, -1, true, into);
            Follow(t, grip, x, y, first, 1, false, into);
        }

        // One half of the chain, from the fingers to its loose end.
        static void Follow(float t, float grip, float x, float y, int from, int step, bool front, Node[] into)
        {
            const int cuts = 3;
            float along = 0f;
            for (int i = from; i >= 0 && i < NodeCount; i += step)
            {
                float piece = (Math.Abs(i * NodeStep - grip) - along) / cuts;
                for (int c = 0; c < cuts; c++)
                {
                    float a = Radians(Degrees(t, along + piece / 2f, front));
                    x += Sin(a) * piece;
                    y -= Cos(a) * piece;
                    along += piece;
                }
                into[i] = new Node { X = x, Y = y, Degrees = Degrees(t, along, front), Front = front };
            }
        }

        // Which way the chain points that far from the fingers.
        static float Degrees(float t, float along, bool front)
        {
            float q = t - LagPerUnit * along;
            // In the air it is one stiff line.
            float stiff = Ease((t - 7.9f) / 0.15f) * (1f - Ease((t - TossEnd) / 0.22f));
            float spin = Spin.At(q);
            spin += (Spin.At(t) - spin) * stiff;
            float drag = (HandX(q) - HandX(q - DragSeconds)) / DragSeconds * DragDegrees * Math.Min(1f, along / DragUnits);
            float sway = (SwayDegrees * Sin(TwoPi * q / LoopSeconds * SwaysPerLoop) * Math.Min(1f, along / SwayUnits) - drag) * (1f - stiff);
            if (!front) return spin + sway;
            // The short half goes over the finger and down; to change sides it swings through straight up.
            float right = DrapeDegrees * (1f - Ease((along + DrapeStart) / DrapeUnits));
            float over = right + (360f - 2f * right) * Side.At(q);
            return over + (180f - over) * stiff + spin + sway;
        }

        static float Air(float t) => Math.Max(0f, Math.Min(1f, (t - TossStart) / (TossEnd - TossStart)));

        static float Hump(float u) => Sin(TwoPi / 2f * Math.Min(1f, Math.Max(0f, u)));

        internal static float Ease(float u)
        {
            u = Math.Min(1f, Math.Max(0f, u));
            return u * u * (3f - 2f * u);
        }

        static float Radians(float degrees) => degrees * TwoPi / 360f;

        static float Sin(float radians) => (float)Math.Sin(radians);

        static float Cos(float radians) => (float)Math.Cos(radians);

        // Values at moments, eased between them and held after the last.
        sealed class Track
        {
            readonly float[] keys;

            // Time and value in turn.
            public Track(params float[] keys) => this.keys = keys;

            public float At(float t)
            {
                if (t <= keys[0]) return keys[1];
                for (int i = 2; i < keys.Length; i += 2)
                    if (t <= keys[i]) return keys[i - 1] + (keys[i + 1] - keys[i - 1]) * Ease((t - keys[i - 2]) / (keys[i] - keys[i - 2]));
                return keys[keys.Length - 1];
            }
        }
    }
}
