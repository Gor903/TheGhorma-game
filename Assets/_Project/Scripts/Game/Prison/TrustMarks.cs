using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // Five marks that fill green with a prisoner's trust; at none a red frame says he is angry.
    public sealed class TrustMarks
    {
        public const int Count = TrustRecord.Most;
        // Concept pixels the frame stands out from the marks, and how thick its line is.
        public const float FramePad = 8f;
        public const float FrameBorder = 3f;

        readonly Image frame;
        readonly Image inside;
        readonly Image[] marks = new Image[Count];
        readonly PrisonViewConfig look;

        // Children are placed from the parent's top left, since this node has no size and sits on that corner.
        public RectTransform Root { get; }
        public int Lit { get; private set; }
        public bool FrameShown => frame.enabled;

        public TrustMarks(Transform parent, string name, Sprite mark, Sprite square, ViewConfig view, Color insideColor)
        {
            look = view.prison;
            Root = ShopUi.Node(parent, name);
            Root.anchorMin = Root.anchorMax = Root.pivot = new Vector2(0f, 1f);
            Root.anchoredPosition = Vector2.zero;
            Root.sizeDelta = Vector2.zero;
            frame = ShopUi.Picture(Root, "Frame", square, view.alert);
            inside = ShopUi.Picture(Root, "Inside", square, insideColor);
            for (int i = 0; i < Count; i++) marks[i] = ShopUi.Picture(Root, "Mark" + i, mark, look.markEmpty);
            Show(0);
        }

        public void Show(int trust)
        {
            Lit = Mathf.Clamp(trust, 0, Count);
            for (int i = 0; i < Count; i++) marks[i].color = i < Lit ? look.trustUp : look.markEmpty;
            frame.enabled = inside.enabled = Lit == 0;
        }

        // x is the first mark's left edge and middleY the row's middle, from the parent's top left; sizes are pixels, unit scales the frame.
        public void Place(float x, float middleY, float w, float h, float pitch, float unit)
        {
            for (int i = 0; i < Count; i++) ShopUi.Place(marks[i].rectTransform, new Box(x + i * pitch, middleY - h / 2f, w, h));
            float pad = FramePad * unit;
            float border = FrameBorder * unit;
            var outer = new Box(x - pad, middleY - h / 2f - pad, (Count - 1) * pitch + w + 2f * pad, h + 2f * pad);
            ShopUi.Place(frame.rectTransform, outer);
            ShopUi.Place(inside.rectTransform, new Box(outer.X + border, outer.Y + border, outer.W - 2f * border, outer.H - 2f * border));
        }
    }
}
