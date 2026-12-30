using System;

namespace Hidden.Game
{
    // Where the friend's button goes, in screen pixels from the bottom left: under the hint on a tall screen, left of it on a short one.
    public readonly struct CallLayout
    {
        const float ConceptWidth = 1080f;
        const float Side = 48f;
        const float Gap = 24f;
        const float Edge = 12f;
        const float Height = 110f;
        const float Width = 282f;
        const float MostWidth = 464f;
        const float FontPixels = 48f;
        // From this much free height the hint still fits above the button.
        const float StackedFrom = 300f;
        const float StackedBottom = 48f;

        public readonly float X;
        public readonly float Y;
        public readonly float W;
        public readonly float H;
        public readonly float Font;
        // What the hint's layout gets instead of the screen's own insets.
        public readonly float HintLeft;
        public readonly float HintBottom;

        // `right` is the left edge of the first item button, or the safe area's right edge when there is none.
        public CallLayout(float width, float insetLeft, float insetBottom, float right, float belowBoard)
        {
            float scale = width / ConceptWidth;
            float free = belowBoard - insetBottom;
            Font = FontPixels * scale;
            X = insetLeft + Side * scale;
            if (free >= StackedFrom * scale)
            {
                Y = insetBottom + StackedBottom * scale;
                W = Math.Min(right - Gap * scale - X, MostWidth * scale);
                H = Height * scale;
                HintLeft = insetLeft;
                HintBottom = Y + H;
                return;
            }
            W = Width * scale;
            H = Math.Min(Height * scale, free - 2f * Edge * scale);
            Y = insetBottom + (free - H) / 2f;
            HintLeft = X + W + (Gap - Side) * scale;
            HintBottom = insetBottom;
        }
    }
}
