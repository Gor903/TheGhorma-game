using Hidden.Core;
using Hidden.Game;
using NUnit.Framework;
using UnityEngine;

namespace Hidden.Tests.Game
{
    // The editor's fake ads act out what the menu chose, also while play mode runs.
    public class EditorAdsTests
    {
        bool hadAnswer;
        int answer;

        [SetUp]
        public void Save()
        {
            hadAnswer = PlayerPrefs.HasKey(EditorAds.AnswerKey);
            answer = PlayerPrefs.GetInt(EditorAds.AnswerKey);
            PlayerPrefs.DeleteKey(EditorAds.AnswerKey);
        }

        [TearDown]
        public void Restore()
        {
            if (hadAnswer) PlayerPrefs.SetInt(EditorAds.AnswerKey, answer);
            else PlayerPrefs.DeleteKey(EditorAds.AnswerKey);
        }

        [Test]
        public void TheAnswer_IsFinishes_UntilTheMenuChangesIt_AndStays()
        {
            Assert.AreEqual(AdAnswer.Finishes, EditorAds.Answer);

            EditorAds.Answer = AdAnswer.ClosesEarly;

            Assert.AreEqual(AdAnswer.ClosesEarly, EditorAds.Answer);
        }

        [Test]
        public void AnUnknownSavedAnswer_ReadsAsFinishes()
        {
            PlayerPrefs.SetInt(EditorAds.AnswerKey, 99);

            Assert.AreEqual(AdAnswer.Finishes, EditorAds.Answer);
        }

        [Test]
        public void TheServiceTheEditorUses_FollowsTheSavedAnswerAtEachCall()
        {
            var service = new EditorAdService(() => EditorAds.Answer);
            string order = "";

            EditorAds.Answer = AdAnswer.NoneLoaded;
            Assert.IsFalse(service.IsReady(AdSpot.Money));

            EditorAds.Answer = AdAnswer.ClosesEarly;
            Assert.IsTrue(service.IsReady(AdSpot.Money));
            service.Show(AdSpot.Money, () => order += "R", () => order += "C");
            Assert.AreEqual("C", order);
        }

        [Test]
        public void ThePrefsKey_IsTheOneTheMenuResets()
        {
            Assert.AreEqual("editor_ad_answer", EditorAds.AnswerKey);
            CollectionAssert.Contains(Hidden.Editor.ShopTools.ResetKeys, EditorAds.AnswerKey);
        }
    }
}
