using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Tests.Game
{
    // What the three prisoner screens must keep: every word on the screen, at every size.
    static class TalkChecks
    {
        const int MostCopies = 40;

        // The pieces of his face and arms are made only for a man who feels something.
        public static bool HasMood(Component screen) => Named(screen, "Mood") != null;

        public static int SteamShown(Component screen)
        {
            int shown = 0;
            foreach (Image image in screen.GetComponentsInChildren<Image>())
                if (image.name.StartsWith("Steam") && image.enabled) shown++;
            return shown;
        }

        public static Transform Named(Component screen, string name) => screen.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == name);

        public static void EveryTextFits(Component screen)
        {
            Canvas.ForceUpdateCanvases();
            foreach (Text text in screen.GetComponentsInChildren<Text>())
            {
                if (text.text.Length == 0 || !text.gameObject.activeInHierarchy) continue;
                if (text.resizeTextForBestFit) Assert.IsTrue(ShowsAll(text), text.name + ": " + text.text);
                else Assert.LessOrEqual(text.preferredWidth, text.rectTransform.rect.width + 1f, text.name + ": " + text.text);
            }
        }

        // A longer text stands in for a phone's wider font.
        public static void TooWideWordsGetSmaller(Component screen, params string[] names)
        {
            foreach (string name in names)
            {
                Text text = screen.GetComponentsInChildren<Text>().First(t => t.name == name);
                Overflow(text);
                Assert.IsTrue(ShowsAll(text), name);
            }
        }

        // Adds whole copies of the words until they no longer fit their box.
        static void Overflow(Text text)
        {
            string one = text.text;
            for (int copies = 0; copies < MostCopies && text.preferredHeight <= text.rectTransform.rect.height; copies++) text.text += " " + one;
            Assert.Greater(text.preferredHeight, text.rectTransform.rect.height, text.name + ": the setup needs a text that does not fit");
        }

        static bool ShowsAll(Text text)
        {
            var drawn = new TextGenerator();
            drawn.Populate(text.text, text.GetGenerationSettings(text.rectTransform.rect.size));
            return drawn.characterCountVisible == text.text.Length;
        }
    }
}
