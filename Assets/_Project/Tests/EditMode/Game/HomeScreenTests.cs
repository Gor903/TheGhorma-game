using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    public class HomeScreenTests
    {
        const int MostCopies = 8;
        const float Eps = 0.5f;

        HomeScreen screen;
        Canvas canvas;

        void Open(float width = 1080f, float height = 2400f)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            screen = Object.FindAnyObjectByType<HomeScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(screen, "the scene has no home screen; run tools/bootstrap.sh setup");
            canvas = Object.FindAnyObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(width, height);
            screen.Bind();
            screen.Wear(Look.Default);
            screen.ShowMoney(95);
            screen.Show();
        }

        [Test]
        public void TheHintLine_ShowsWhatItIsTold_AndStartsWithTheHowTo()
        {
            Open();
            Assert.AreEqual(Strings.Get(Strings.Key.PrisonHint), screen.HintText);

            screen.ShowHint("Bring the radio to Nico");

            Assert.AreEqual("Bring the radio to Nico", screen.HintText);
        }

        [Test]
        public void TheFourButtons_AskForTheirThing()
        {
            Open();
            string heard = "";
            screen.EscapeRequested += () => heard += "escape ";
            screen.JobsRequested += () => heard += "jobs ";
            screen.KitRequested += () => heard += "kit ";
            screen.ShopRequested += () => heard += "shop ";

            screen.EscapeButton.onClick.Invoke();
            screen.JobsButton.onClick.Invoke();
            screen.KitButton.onClick.Invoke();
            screen.ShopButton.onClick.Invoke();

            Assert.AreEqual("escape jobs kit shop ", heard);
            Assert.AreEqual("Choose a level", screen.EscapeLevelText);
            Assert.AreEqual("Prison", screen.TitleText);
            Assert.AreEqual("95", screen.BalanceText);
            screen.Hide();
            Assert.IsFalse(screen.IsOpen);
        }

        [Test]
        public void TheNames_AreAllThere()
        {
            Open();
            Assert.AreEqual("Your cell", screen.TagText(0));
            for (int room = 1; room < PrisonMap.Rooms; room++) Assert.AreEqual(Strings.Get(Roster.NameKeys[room]), screen.TagText(room), "room " + room);
            Assert.AreEqual("You", screen.YouText);
        }

        [Test]
        public void TheYouTag_FollowsThePlayer()
        {
            Open();
            screen.MoveYou(new Vec2(6.5f, 10f));
            Vector2 before = screen.YouPosition;

            screen.MoveYou(new Vec2(7.5f, 10f));

            Assert.AreEqual(PrisonPlan.PixelX(7.5f) - PrisonPlan.PixelX(6.5f), screen.YouPosition.x - before.x, Eps);
            Assert.AreEqual(before.y, screen.YouPosition.y, Eps);
        }

        [Test]
        public void ThePopup_SaysWhatWasLost_AndOnlyWhenSomethingWas()
        {
            Open();
            Assert.IsFalse(screen.SeenOpen);
            int read = 0;
            screen.SeenRead += () => read++;

            screen.ShowSeen(3);
            Assert.IsTrue(screen.SeenOpen);
            Assert.AreEqual("Back to your cell!", screen.SeenTitleText);
            StringAssert.Contains("Slick takes his request back", screen.SeenText);

            screen.ShowSeen(-1);
            StringAssert.Contains("In any cell you are safe.", screen.SeenText);
            StringAssert.DoesNotContain("request", screen.SeenText);

            screen.ShowSeen(-1, 5, 5);
            StringAssert.Contains("carried something for Big Sam", screen.SeenText);
            StringAssert.Contains("Big Sam trusts you less", screen.SeenText);

            screen.OkButton.onClick.Invoke();
            Assert.IsFalse(screen.SeenOpen);
            Assert.AreEqual(1, read);
        }

        [Test]
        public void TheNote_SaysWhatTrustIs()
        {
            Open();
            Assert.IsFalse(screen.NoteOpen);
            int read = 0;
            screen.NoteRead += () => read++;

            screen.ShowNote();

            Assert.IsTrue(screen.NoteOpen);
            Assert.AreEqual(Strings.Get(Strings.Key.TrustNoteTitle), screen.NoteTitleText);
            foreach (string key in new[] { Strings.Key.TrustNoteMarks, Strings.Key.TrustNoteUp, Strings.Key.TrustNoteDown, Strings.Key.TrustNoteAngry, Strings.Key.TrustNotePay })
                StringAssert.Contains(Strings.Get(key), screen.NoteText);
            Assert.AreEqual(3, screen.NoteMarks.Lit);
            Assert.IsFalse(screen.NoteMarks.FrameShown);

            screen.NoteOkButton.onClick.Invoke();
            Assert.IsFalse(screen.NoteOpen);
            Assert.AreEqual(1, read);
        }

        [Test]
        public void TheSpeech_ShowsOverOnePrisoner_AndGoes()
        {
            Open();
            var speech = (RectTransform)screen.transform.Find("SafeArea/Speech");
            Assert.AreEqual((-1, false), (screen.SpeechRoom, speech.gameObject.activeSelf));

            screen.ShowSpeech(3);
            Assert.AreEqual((3, true), (screen.SpeechRoom, speech.gameObject.activeSelf));
            Assert.AreEqual("He is in his cell!", speech.GetComponentInChildren<Text>().text);
            float right = speech.anchoredPosition.x;
            float high = speech.anchoredPosition.y;
            var tail = (RectTransform)speech.Find("Tail");
            Assert.Less(tail.anchoredPosition.x, 0f, "he stands at the bars, left in a right cell");

            screen.ShowSpeech(6);
            Assert.Less(speech.anchoredPosition.x, right, "over the left row now");
            Assert.Less(speech.anchoredPosition.y, high, "and lower");
            Assert.Greater(tail.anchoredPosition.x, 0f);

            screen.ShowSpeech(-1);
            Assert.AreEqual((-1, false), (screen.SpeechRoom, speech.gameObject.activeSelf));
        }

        [Test]
        public void TheGift_ShowsOnlyWhenTold()
        {
            Open();
            for (int room = 1; room < PrisonMap.Rooms; room++) Assert.IsFalse(screen.SkillShown(room), "none at first " + room);

            screen.ShowSkill(4, true);
            Assert.IsTrue(screen.SkillShown(4));
            Assert.IsFalse(screen.SkillShown(3));

            screen.ShowSkill(4, false);
            Assert.IsFalse(screen.SkillShown(4));
        }

        [Test]
        public void TheCoverButton_NamesTheFriend_AndTellsOfThePress()
        {
            Open();
            int asked = 0;
            screen.CoverRequested += () => asked++;
            Assert.IsFalse(screen.CoverShown);

            screen.ShowCover(9);
            Assert.IsTrue(screen.CoverShown);
            Assert.AreEqual("Ask Quiet Ed for help", screen.CoverText);
            screen.CoverButton.onClick.Invoke();
            Assert.AreEqual(1, asked);

            screen.ShowCover(2);
            Assert.AreEqual("Ask Old Tom for help", screen.CoverText);
            screen.ShowCover(-1);
            Assert.IsFalse(screen.CoverShown);
        }

        [Test]
        public void TalkAndCover_ShareTheRow_OrTakeItAlone()
        {
            Open();
            int asked = 0;
            screen.TalkRequested += () => asked++;
            Assert.IsFalse(screen.TalkShown || screen.HelperShown);

            screen.ShowCover(9);
            Rect alone = WorldBox(new[] { (RectTransform)screen.CoverButton.transform });
            Assert.IsTrue(screen.HelperShown);

            screen.ShowTalk(1);
            Assert.AreEqual((true, "Talk to Nico"), (screen.TalkShown, screen.TalkText));
            Rect cover = WorldBox(new[] { (RectTransform)screen.CoverButton.transform });
            Rect talk = WorldBox(new[] { (RectTransform)screen.TalkButton.transform });
            Assert.AreEqual((alone.xMin, alone.xMax), (cover.xMin, talk.xMax));
            Assert.LessOrEqual(cover.xMax, talk.xMin + Eps);
            screen.TalkButton.onClick.Invoke();
            Assert.AreEqual(1, asked);

            screen.ShowCover(-1);
            Assert.AreEqual(alone, WorldBox(new[] { (RectTransform)screen.TalkButton.transform }));
            Assert.IsTrue(screen.HelperShown);
            screen.ShowTalk(-1);
            Assert.IsFalse(screen.TalkShown || screen.HelperShown);
            screen.ShowCover(9);
            Assert.AreEqual(alone, WorldBox(new[] { (RectTransform)screen.CoverButton.transform }));
        }

        [Test]
        public void AShortNote_ShowsItsWords_WithoutMarks_AndTheTrustNoteStillHasThem()
        {
            Open();
            var panel = (RectTransform)screen.NoteOkButton.transform.parent;

            screen.ShowNote("Title", "One.", "Two.");
            Assert.IsTrue(screen.NoteOpen);
            Assert.AreEqual(("Title", "One.\n\nTwo."), (screen.NoteTitleText, screen.NoteText));
            Assert.IsFalse(screen.NoteMarks.Root.gameObject.activeSelf);
            float low = panel.rect.height;
            screen.Relayout();
            Assert.AreEqual(low, panel.rect.height, Eps, "a new layout keeps it short");
            screen.NoteOkButton.onClick.Invoke();

            screen.ShowNote();
            Assert.AreEqual(Strings.Get(Strings.Key.TrustNoteTitle), screen.NoteTitleText);
            StringAssert.Contains(Strings.Get(Strings.Key.TrustNoteUp), screen.NoteText);
            Assert.IsTrue(screen.NoteMarks.Root.gameObject.activeSelf);
            Assert.Greater(panel.rect.height, low);
        }

        [Test]
        public void TheCoverButton_SitsBehindThePopupAndTheNote()
        {
            Open();
            screen.ShowCover(9);
            screen.ShowSpeech(3);
            Canvas.ForceUpdateCanvases();
            var button = (RectTransform)screen.CoverButton.transform;
            foreach (Transform cover in new[] { screen.SeenCover, screen.NoteCover })
            {
                Assert.Greater(Order(cover), Order(button), cover.parent.name);
                Assert.Greater(Order(cover), Order(screen.transform.Find("SafeArea/Speech")), cover.parent.name);
            }
            screen.ShowNote();
            Canvas.ForceUpdateCanvases();
            Assert.IsTrue(Covers((RectTransform)screen.NoteCover, button));
        }

        [Test]
        public void TheNote_CoversTheButtons()
        {
            Open();
            screen.ShowNote();
            Canvas.ForceUpdateCanvases();
            var cover = (RectTransform)screen.NoteCover;
            Assert.IsTrue(cover.GetComponent<Graphic>().raycastTarget, "the cover takes the touches");
            foreach (Button button in new[] { screen.EscapeButton, screen.JobsButton, screen.KitButton, screen.ShopButton })
            {
                var rect = (RectTransform)button.transform;
                Assert.IsTrue(Covers(cover, rect), button.name + " is not under the cover");
                Assert.Greater(Order(cover), Order(rect), button.name + " is drawn over the cover");
            }
        }

        [Test]
        public void TheMarks_FollowTheTrust_AndHisOwnCellHasNone()
        {
            Open();
            screen.ShowTrust(3, 3);
            screen.ShowTrust(4, 0);

            Assert.AreEqual(3, screen.Marks(3).Lit);
            Assert.IsFalse(screen.Marks(3).FrameShown);
            Assert.AreEqual(0, screen.Marks(4).Lit);
            Assert.IsTrue(screen.Marks(4).FrameShown, "an angry one has the red frame");
            Assert.IsNull(screen.Marks(0), "the player's own cell has none");
        }

        [Test]
        public void APop_RisesAndGoes_AndSaysWhichWay()
        {
            Open();
            ViewConfig view = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath).view;
            Assert.IsFalse(screen.PopShown(2));

            screen.Pop(2, -1);
            Assert.IsTrue(screen.PopShown(2));
            Assert.AreEqual("-1 trust", screen.PopText(2));
            Assert.AreEqual(view.prison.trustDown, screen.PopColor(2));
            float start = screen.PopPosition(2).y;

            screen.StepPops(view.prison.popSeconds / 2f);
            Assert.Greater(screen.PopPosition(2).y, start, "it floats up");

            screen.StepPops(view.prison.popSeconds);
            Assert.IsFalse(screen.PopShown(2));

            screen.Pop(3, 1);
            Assert.AreEqual("+1 trust", screen.PopText(3));
            Assert.AreEqual(view.prison.trustUp, screen.PopColor(3));
        }

        [Test]
        public void APop_HasADarkEdge_OfAFifthOfItsFont()
        {
            Open();
            ViewConfig view = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath).view;
            screen.Pop(2, -1);
            Text pop = screen.GetComponentsInChildren<Text>().First(t => t.name == "Pop2");
            var edge = pop.GetComponent<Outline>();
            Assert.IsNotNull(edge, "the pop has no edge");
            Assert.AreEqual(view.prison.popEdge, edge.effectColor);
            Assert.AreEqual(0.2f * pop.fontSize, 2f * edge.effectDistance.x, 0.5f, "half of the line lies on each side");
            Assert.AreEqual(0.2f * pop.fontSize, 2f * Mathf.Abs(edge.effectDistance.y), 0.5f);
        }

        [Test]
        public void ALongStep_EndsThePop()
        {
            Open();
            screen.Pop(2, 1);
            screen.StepPops(1000f);
            Assert.IsFalse(screen.PopShown(2));
        }

        [Test]
        public void APopAgain_StartsOver_AndARelayoutDoesNot()
        {
            Open();
            screen.Pop(2, 1);
            float start = screen.PopPosition(2).y;
            screen.StepPops(0.5f);
            float later = screen.PopPosition(2).y;

            screen.Relayout();
            Assert.AreEqual(later, screen.PopPosition(2).y, Eps, "a new layout keeps the time");

            screen.Pop(2, -1);
            Assert.AreEqual(start, screen.PopPosition(2).y, Eps, "a new change starts over");
        }

        [Test]
        public void ThePops_TakeNoTouch_AndSitBehindThePopup()
        {
            Open();
            screen.Pop(2, 1);
            foreach (Graphic graphic in screen.GetComponentsInChildren<Graphic>(true).Where(g => g.name.StartsWith("Pop") || g.name.StartsWith("Marks")))
                Assert.IsFalse(graphic.raycastTarget, graphic.name);
            int pop = screen.GetComponentsInChildren<Transform>(true).First(t => t.name == "Pop2").GetSiblingIndex();
            Assert.Less(pop, screen.SeenCover.parent.GetSiblingIndex(), "the seen popup comes last, so it covers the pops");
        }

        [Test]
        public void ThePopup_SaysWhoseTrustFell()
        {
            Open();
            screen.ShowSeen(3, -1, 3);
            StringAssert.Contains(Strings.Get(Strings.Key.SeenLetDown, Roster.Name(3)), screen.SeenText);
            StringAssert.Contains("Slick takes his request back", screen.SeenText);
        }

        [Test]
        public void ThePopup_WithoutAFall_NamesNobody()
        {
            Open();
            screen.ShowSeen(3);
            StringAssert.DoesNotContain("trusts you less", screen.SeenText);
            screen.ShowSeen(-1);
            StringAssert.DoesNotContain("trusts you less", screen.SeenText);
        }

        [Test]
        public void TheBadge_NamesEveryRank_AndWhatItPays()
        {
            Open();
            ViewConfig view = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath).view;
            string[] names = { "New guy", "Helper", "Respected", "Legend" };
            for (int rank = 0; rank < names.Length; rank++)
            {
                screen.ShowRank(rank, rank == 0 ? 0 : rank * 10);
                Assert.AreEqual(names[rank], screen.BadgeText, "rank " + rank);
                Assert.AreEqual(rank == 0 ? "Normal pay" : "They pay you +" + rank * 10 + "%", screen.BadgePayText);
                Assert.AreEqual(view.prison.rankStars[rank], screen.BadgeStarColor);
            }
            screen.ShowRank(99, 50);
            Assert.AreEqual("Legend", screen.BadgeText, "a rank past the last is the last");
        }

        [Test]
        public void ThePopup_CoversTheButtons()
        {
            Open();
            screen.ShowSeen(3);
            Canvas.ForceUpdateCanvases();
            var cover = (RectTransform)screen.SeenCover;
            Assert.IsTrue(cover.GetComponent<Graphic>().raycastTarget, "the cover takes the touches");
            foreach (Button button in new[] { screen.EscapeButton, screen.JobsButton, screen.KitButton, screen.ShopButton })
            {
                var rect = (RectTransform)button.transform;
                Assert.IsTrue(Covers(cover, rect), button.name + " is not under the cover");
                Assert.Greater(Order(cover), Order(rect), button.name + " is drawn over the cover");
            }
        }

        // The index of the branch under the screen's safe area that holds the thing, so draw order can be compared.
        static int Order(Transform t)
        {
            while (t.parent != null && t.parent.name != "SafeArea") t = t.parent;
            return t.GetSiblingIndex();
        }

        static bool Covers(RectTransform outer, RectTransform inner)
        {
            var corners = new Vector3[4];
            inner.GetWorldCorners(corners);
            var big = new Vector3[4];
            outer.GetWorldCorners(big);
            return corners.All(c => c.x >= big[0].x - Eps && c.x <= big[2].x + Eps && c.y >= big[0].y - Eps && c.y <= big[2].y + Eps);
        }

        static Rect WorldBox(IEnumerable<RectTransform> rects)
        {
            var corners = new Vector3[4];
            Rect box = default;
            bool first = true;
            foreach (RectTransform rect in rects)
            {
                rect.GetWorldCorners(corners);
                var one = Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
                box = first ? one : Rect.MinMaxRect(Mathf.Min(box.xMin, one.xMin), Mathf.Min(box.yMin, one.yMin), Mathf.Max(box.xMax, one.xMax), Mathf.Max(box.yMax, one.yMax));
                first = false;
            }
            return box;
        }

        Transform PopupPart(string name) => screen.transform.Find("SafeArea/Seen/Popup/" + name);

        static Rect FigureBox(Transform figure) =>
            WorldBox(figure.GetComponentsInChildren<Image>().Where(i => i.enabled && i.sprite != null).Select(i => i.rectTransform));

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2640f)]
        [TestCase(720f, 1600f)]
        [TestCase(1600f, 2560f)]
        [TestCase(966f, 2147f)]
        public void ThePopupsFigures_AndTheirSign_LieInsideItsPanel(float width, float height)
        {
            Open(width, height);
            screen.ShowSeen(3);
            screen.Relayout();
            Canvas.ForceUpdateCanvases();

            Rect panel = WorldBox(new[] { (RectTransform)PopupPart("Guard").parent });
            Rect guard = FigureBox(PopupPart("Guard"));
            Rect player = FigureBox(PopupPart("Player"));
            Rect sign = WorldBox(new[] { (RectTransform)PopupPart("Alert") });

            foreach (Rect box in new[] { guard, player, sign })
                Assert.IsTrue(panel.xMin <= box.xMin + Eps && panel.xMax >= box.xMax - Eps && panel.yMin <= box.yMin + Eps && panel.yMax >= box.yMax - Eps, "outside the panel: " + box + " in " + panel);
            Assert.Less(guard.center.x, sign.center.x, "the sign sits between the heads");
            Assert.Greater(player.center.x + player.width / 2f, sign.center.x);
            Assert.Greater(sign.center.y, panel.yMax - panel.height * 0.35f, "near the top of the panel, over the heads and not the chests");
        }

        [Test]
        public void ThePopupsFigures_HoldTheirArmsAsInTheConcept()
        {
            Open();
            screen.ShowSeen(3);

            Assert.AreEqual(-10f, Mathf.DeltaAngle(0f, PopupPart("Guard/NearArm").localEulerAngles.z), Eps, "the guard's far side hangs a little out");
            Assert.AreEqual(62f, Mathf.DeltaAngle(0f, PopupPart("Guard/FarArm").localEulerAngles.z), Eps, "and his other hand reaches to the prisoner");
            Assert.AreEqual(-20f, Mathf.DeltaAngle(0f, PopupPart("Player/NearArm").localEulerAngles.z), Eps);
            Assert.AreEqual(20f, Mathf.DeltaAngle(0f, PopupPart("Player/FarArm").localEulerAngles.z), Eps);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheMiddle_TakesNoTouch_OnlyTheButtonsDo(bool withHelpers)
        {
            Open();
            screen.ShowSpeech(withHelpers ? 3 : -1);
            screen.ShowCover(withHelpers ? 9 : -1);
            screen.ShowTalk(withHelpers ? 9 : -1);
            foreach (Graphic graphic in screen.GetComponentsInChildren<Graphic>().Where(g => g.raycastTarget))
                Assert.IsNotNull(graphic.GetComponentInParent<Button>(), graphic.name + " would stop the stick");
        }

        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 1920f)]
        public void EveryText_FitsItsPlace(float width, float height)
        {
            Open(width, height);
            screen.ShowNote();
            screen.ShowSpeech(3);
            screen.ShowCover(9);
            screen.ShowTalk(9);
            screen.ShowRank(3, 50);
            for (int room = 1; room < PrisonMap.Rooms; room++) screen.ShowTrust(room, room % 6);
            screen.Pop(2, 1);
            screen.Pop(3, -1);
            screen.StepPops(0.3f);
            screen.ShowSeen(3, -1, 3);
            AssertEveryTextFits();
            screen.ShowSeen(-1, 2, 2);
            AssertEveryTextFits();

            string name = Roster.Name(9);
            screen.ShowNote(Strings.Get(Strings.Key.SnitchNoteTitle, name), Strings.Get(Strings.Key.SnitchNote), Strings.Get(Strings.Key.SnitchNoteEnd));
            AssertEveryTextFits();
            screen.ShowNote(Strings.Get(Strings.Key.CoverNoteTitle, name), Strings.Get(Strings.Key.CoverNote, name), Strings.Get(Strings.Key.CoverNoteOnce));
            AssertEveryTextFits();
            screen.ShowNote(Strings.Get(Strings.Key.SkillNoteTitle, name), Strings.Get(Strings.Key.HeartsNote, 1), Strings.Get(Strings.Key.SkillNoteEnd));
            AssertEveryTextFits();
            screen.ShowNote(Strings.Get(Strings.Key.SkillNoteTitle, name), Strings.Get(Strings.Key.CheaperNote, 20), Strings.Get(Strings.Key.SkillNoteEnd));
            AssertEveryTextFits();
            screen.ShowNote(Strings.Get(Strings.Key.RivalsTitle, name), Strings.Get(Strings.Key.NoteRivals, Roster.Name(5), name));
            AssertEveryTextFits();
            screen.ShowNote(Strings.Get(Strings.Key.GossipTitle), Strings.Get(Strings.Key.NoteGossip, Roster.Name(2), name));
            AssertEveryTextFits();
            screen.ShowNote(Strings.Get(Strings.Key.FavorTitle, name), Strings.Get(Strings.Key.FavorNote, name), Strings.Get(Strings.Key.FavorNoteEnd));
            AssertEveryTextFits();
            screen.ShowNote(Strings.Get(Strings.Key.TogetherAsk, name), Strings.Get(Strings.Key.TogetherNote, name), Strings.Get(Strings.Key.FavorNote, name));
            AssertEveryTextFits();
            foreach (string key in new[] { Strings.Key.SkillSteal, Strings.Key.SkillGift, Strings.Key.SkillJobs, Strings.Key.SkillNoise, Strings.Key.SkillName, Strings.Key.SkillEnvelope, Strings.Key.SkillDoors })
            {
                screen.ShowNote(Strings.Get(Strings.Key.SkillNoteTitle, name), Strings.Get(key, 50), Strings.Get(Strings.Key.SkillNoteEnd));
                AssertEveryTextFits();
            }
        }

        void AssertEveryTextFits()
        {
            Canvas.ForceUpdateCanvases();
            foreach (Text text in screen.GetComponentsInChildren<Text>())
            {
                if (text.text.Length == 0) continue;
                Rect box = text.rectTransform.rect;
                if (text.resizeTextForBestFit) Assert.IsTrue(ShowsAll(text), text.name + ": " + text.text);
                else Assert.LessOrEqual(text.preferredWidth, box.width + 1f, text.name + ": " + text.text);
            }
        }

        // A longer text stands in for a phone's wider font.
        [Test]
        public void WordsTooWideForTheirPlace_GetSmaller_AndAreAllThere()
        {
            Open();
            screen.ShowSeen(3);
            foreach (string name in new[] { "SeenText", "Hint", "EscapeLabel" })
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
