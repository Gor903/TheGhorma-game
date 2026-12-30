using Hidden.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Tests.Game
{
    public class TrustMarksTests
    {
        const float Eps = 0.01f;

        GameObject host;
        TrustMarks marks;
        ViewConfig view;

        [SetUp]
        public void Make()
        {
            host = new GameObject("Host", typeof(RectTransform));
            view = new ViewConfig();
            Sprite sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            marks = new TrustMarks(host.transform, "Marks", sprite, sprite, view, Color.black);
        }

        [TearDown]
        public void Clean() => Object.DestroyImmediate(host);

        [Test]
        public void AtZero_TheFrameIsOn_AndNothingIsGreen()
        {
            marks.Show(0);
            Assert.IsTrue(marks.FrameShown);
            Assert.AreEqual(0, marks.Lit);
            for (int i = 0; i < TrustMarks.Count; i++) Assert.AreEqual(view.prison.markEmpty, Mark(i).color);
        }

        [Test]
        public void AtThree_ThreeAreGreen_AndTheFrameIsOff()
        {
            marks.Show(3);
            Assert.IsFalse(marks.FrameShown);
            Assert.AreEqual(3, marks.Lit);
            for (int i = 0; i < TrustMarks.Count; i++) Assert.AreEqual(i < 3 ? view.prison.trustUp : view.prison.markEmpty, Mark(i).color, "mark " + i);
        }

        [TestCase(-4, 0)]
        [TestCase(5, 5)]
        [TestCase(99, 5)]
        public void ATrustOutOfRange_IsKeptInsideIt(int trust, int lit)
        {
            marks.Show(trust);
            Assert.AreEqual(lit, marks.Lit);
        }

        [Test]
        public void NoPieceTakesATouch()
        {
            foreach (Graphic graphic in host.GetComponentsInChildren<Graphic>(true)) Assert.IsFalse(graphic.raycastTarget, graphic.name);
        }

        [Test]
        public void Place_SpreadsTheMarksByThePitch_AndWrapsTheFrameAroundThem()
        {
            marks.Show(0);
            marks.Place(100f, 50f, 26f, 17f, 32f, 1f);

            for (int i = 0; i < TrustMarks.Count; i++)
            {
                Assert.AreEqual(100f + 32f * i, Mark(i).rectTransform.anchoredPosition.x, Eps, "mark " + i);
                Assert.AreEqual(26f, Mark(i).rectTransform.sizeDelta.x, Eps);
                Assert.AreEqual(-(50f - 17f / 2f), Mark(i).rectTransform.anchoredPosition.y, Eps);
            }
            RectTransform frame = (RectTransform)marks.Root.Find("Frame");
            Assert.AreEqual(100f - TrustMarks.FramePad, frame.anchoredPosition.x, Eps);
            Assert.AreEqual(4f * 32f + 26f + 2f * TrustMarks.FramePad, frame.sizeDelta.x, Eps);
            Assert.AreEqual(17f + 2f * TrustMarks.FramePad, frame.sizeDelta.y, Eps);
        }

        Image Mark(int i) => marks.Root.Find("Mark" + i).GetComponent<Image>();
    }
}
