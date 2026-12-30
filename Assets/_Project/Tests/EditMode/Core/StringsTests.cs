using System.Reflection;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class StringsTests
    {
        [Test]
        public void EveryKey_HasText()
        {
            int count = 0;
            foreach (FieldInfo field in typeof(Strings.Key).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                var key = (string)field.GetRawConstantValue();
                Assert.IsTrue(Strings.TryGet(key, out string value), "missing " + key);
                Assert.IsNotEmpty(value, "empty " + key);
                Assert.AreEqual(value, Strings.Get(key));
                count++;
            }
            Assert.Greater(count, 0);
        }

        [Test]
        public void Get_FormatsTheArgument()
        {
            Assert.AreEqual("Level 3", Strings.Get(Strings.Key.LevelNumber, 3));
        }

        [Test]
        public void TheLaundryHint_BreaksAfterTheFirstSentence()
        {
            Assert.AreEqual("Drag each piece to its basket.\nYou are paid when all 12 are sorted.", Strings.Get(Strings.Key.LaundryHint, 12));
        }

        [Test]
        public void Get_UnknownKey_ReturnsTheKey()
        {
            Assert.AreEqual("no_such_key", Strings.Get("no_such_key"));
        }

        [Test]
        public void ShopTexts_AreWorded()
        {
            Assert.AreEqual("Buy for $1.99", Strings.Get(Strings.Key.BuyFor, "$1.99"));
            Assert.AreEqual("Gold chain is yours!", Strings.Get(Strings.Key.ItemIsYours, Strings.Get(Strings.Key.ItemGoldChain)));
            Assert.AreEqual("Prayer beads are yours!", Strings.Get(Strings.Key.ItemsAreYours, Strings.Get(Strings.Key.ItemPrayerBeads)));
            Assert.AreEqual("Tone 5", Strings.Get(Strings.Key.ItemTone5));
            Assert.AreEqual("Restore purchases", Strings.Get(Strings.Key.RestorePurchases));
        }

        [Test]
        public void TheRelationsWords_AreExact()
        {
            Assert.AreEqual("My cell! Get out!", Strings.Get(Strings.Key.PeaceGetOut));
            Assert.AreEqual("Give a gift", Strings.Get(Strings.Key.PeaceGift));
            Assert.AreEqual("Work for free", Strings.Get(Strings.Key.PeaceWork));
            Assert.AreEqual("Hm. For me?", Strings.Get(Strings.Key.PeaceForMe));
            Assert.AreEqual("OK. Come in.", Strings.Get(Strings.Key.PeaceComeIn));
            Assert.AreEqual("Give him a gift or do a job for free, and he will let you in again.", Strings.Get(Strings.Key.PeaceNote));
            Assert.AreEqual("Free", Strings.Get(Strings.Key.JobFree));
            Assert.AreEqual("Done! Nico forgives you.", Strings.Get(Strings.Key.JobForgiven, "Nico"));
            Assert.AreEqual("+1 trust", Strings.Get(Strings.Key.TrustUp));
            Assert.AreEqual("-1 trust", Strings.Get(Strings.Key.TrustDown));
            Assert.AreEqual("Nico trusts you less now: -1 trust.", Strings.Get(Strings.Key.SeenLetDown, "Nico"));
            Assert.AreEqual("New guy", Strings.Get(Strings.Key.RankNew));
            Assert.AreEqual("Helper", Strings.Get(Strings.Key.RankHelper));
            Assert.AreEqual("Respected", Strings.Get(Strings.Key.RankRespected));
            Assert.AreEqual("Legend", Strings.Get(Strings.Key.RankLegend));
            Assert.AreEqual("They pay you +25%", Strings.Get(Strings.Key.RankPays, 25));
            Assert.AreEqual("Normal pay", Strings.Get(Strings.Key.RankNormal));
            Assert.AreEqual("He is in his cell!", Strings.Get(Strings.Key.SnitchSays));
            Assert.AreEqual("Ask Nico for help", Strings.Get(Strings.Key.CoverAsk, "Nico"));
            Assert.AreEqual("Nico told the guard!", Strings.Get(Strings.Key.SnitchNoteTitle, "Nico"));
            Assert.AreEqual("He is angry, so he calls the guard to your cell. You are safe inside.", Strings.Get(Strings.Key.SnitchNote));
            Assert.AreEqual("Make peace with him and he stops.", Strings.Get(Strings.Key.SnitchNoteEnd));
            Assert.AreEqual("Nico can help you", Strings.Get(Strings.Key.CoverNoteTitle, "Nico"));
            Assert.AreEqual("Press \"Ask Nico for help\". He makes noise and the guard goes to look at him.", Strings.Get(Strings.Key.CoverNote, "Nico"));
            Assert.AreEqual("Each friend can do it once before your next level.", Strings.Get(Strings.Key.CoverNoteOnce));
            Assert.AreEqual("Nico is your best friend", Strings.Get(Strings.Key.SkillNoteTitle, "Nico"));
            Assert.AreEqual("He gives you +1 heart in every level.", Strings.Get(Strings.Key.HeartsNote, 1));
            Assert.AreEqual("Escape items cost 20% less for you.", Strings.Get(Strings.Key.CheaperNote, 20));
            Assert.AreEqual("It lasts as long as he trusts you this much.", Strings.Get(Strings.Key.SkillNoteEnd));
            Assert.AreEqual("You need these items. Slick: -20%", Strings.Get(Strings.Key.LevelNeedsCheaper, "Slick", 20));
        }

        [Test]
        public void RewardTexts_AreWorded()
        {
            Assert.AreEqual("Level 3: escaped!", Strings.Get(Strings.Key.LevelEscaped, 3));
            Assert.AreEqual("Nobody noticed you", new RewardLine(RewardKind.Unseen, 30).Text);
            Assert.AreEqual("Finished with 3 hearts", new RewardLine(RewardKind.Hearts, 20, 3f).Text);
            Assert.AreEqual("Escaped in 30 seconds", new RewardLine(RewardKind.Fast, 15, 30f).Text);
            Assert.AreEqual("Escaped in 7.5 seconds", new RewardLine(RewardKind.Fast, 15, 7.5f).Text);
            Assert.AreEqual("Found the envelope", new RewardLine(RewardKind.Envelope, 25).Text);
            Assert.AreEqual("Stolen from a guard", new RewardLine(RewardKind.Stolen, 20, 1f).Text);
            Assert.AreEqual("Stolen from 2 guards", new RewardLine(RewardKind.Stolen, 20, 2f).Text);
            Assert.AreEqual("+35", MoneyText.Gain(35));
            Assert.AreEqual("+1,200", MoneyText.Gain(1200));
            Assert.AreEqual("Get close behind a guard and you steal 10 to 50", Strings.Get(Strings.Key.HintSteal, 10, 50));
        }
    }
}
