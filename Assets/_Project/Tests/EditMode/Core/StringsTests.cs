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
            Assert.AreEqual("Each friend helps once before a level.", Strings.Get(Strings.Key.CoverNoteOnce));
            Assert.AreEqual("Nico is your best friend", Strings.Get(Strings.Key.SkillNoteTitle, "Nico"));
            Assert.AreEqual("He gives you +1 heart in every level.", Strings.Get(Strings.Key.HeartsNote, 1));
            Assert.AreEqual("Escape items cost 20% less for you.", Strings.Get(Strings.Key.CheaperNote, 20));
            Assert.AreEqual("It lasts as long as he trusts you this much.", Strings.Get(Strings.Key.SkillNoteEnd));
            Assert.AreEqual("You need these items. Slick: -20%", Strings.Get(Strings.Key.LevelNeedsCheaper, "Slick", 20));
        }

        [Test]
        public void RelationTexts_AreWorded()
        {
            Assert.AreEqual("Nico is not happy", Strings.Get(Strings.Key.RivalsTitle, "Nico"));
            Assert.AreEqual("Friends talk", Strings.Get(Strings.Key.GossipTitle));
            Assert.AreEqual("Tom and Ed are friends. If you help one or let one down, the other hears about it.", Strings.Get(Strings.Key.NoteGossip, "Tom", "Ed"));
            Assert.AreEqual("He trusts you, so he lies less. Still look at the signs.", Strings.Get(Strings.Key.LoanHonest));
            Assert.AreEqual("The steps show a way out. Stop and wait when a guard is near.", Strings.Get(Strings.Key.HintWay));
            Assert.AreEqual("The steps show a way out, but only if you use your items.", Strings.Get(Strings.Key.HintWayItems));
            Assert.AreEqual("Talk to Nico", Strings.Get(Strings.Key.TalkTo, "Nico"));
            Assert.AreEqual("Hey, friend. What do you need?", Strings.Get(Strings.Key.TalkHello));
            Assert.AreEqual("Nico has something for you", Strings.Get(Strings.Key.FavorTitle, "Nico"));
            Assert.AreEqual("Go to his cell, stand next to him and press \"Talk to Nico\".", Strings.Get(Strings.Key.FavorNote, "Nico"));
            Assert.AreEqual("Good friends give you things and tell you their stories.", Strings.Get(Strings.Key.FavorNoteEnd));
            Assert.AreEqual("He can give you one thing now. You pay with one job, not with money.", Strings.Get(Strings.Key.FavorOffer));
            Assert.AreEqual("You got: Smoke can", Strings.Get(Strings.Key.FavorGot, "Smoke can"));
            Assert.AreEqual("Your next job for him pays nothing. After it he can give you another thing.", Strings.Get(Strings.Key.FavorPayBack));
            Assert.AreEqual("Done! You owe Nico nothing now.", Strings.Get(Strings.Key.JobPaidBack, "Nico"));
            Assert.AreEqual("You are safe from him until the day ends. The shield at your cell shows it.", Strings.Get(Strings.Key.ProtectionNote));
            Assert.AreEqual("You are safe from him until you win a level. The shield at your cell shows it.", Strings.Get(Strings.Key.ProtectionNoteWin));
            Assert.AreEqual("Somebody wants to tell the guard about you. I can stop him.", Strings.Get(Strings.Key.ProtectionAsk));
            Assert.AreEqual("If you say no, he trusts you 1 less.", Strings.Get(Strings.Key.ProtectionAskNote));
            Assert.AreEqual("Done! Nico keeps them quiet for now.", Strings.Get(Strings.Key.JobGuarded, "Nico"));
            Assert.AreEqual("Ask for: Smoke can", Strings.Get(Strings.Key.FavorAsk, "Smoke can"));
            Assert.AreEqual("Listen to his story", Strings.Get(Strings.Key.StoryAsk));
            Assert.AreEqual("He also showed you a way out. You will see his steps in your next level.", Strings.Get(Strings.Key.StoryWay));
            Assert.AreEqual("Rookie asks everybody to help you. Each friend can make noise 2 times.", Strings.Get(Strings.Key.SkillNoise, 2));
            Assert.AreEqual("Quiet Ed speaks well of you. Your good name grows 2 times faster.", Strings.Get(Strings.Key.SkillName, 2));
            Assert.AreEqual("You owe Nico one free job", Strings.Get(Strings.Key.FavorOwed, "Nico"));
        }

        [Test]
        public void TogetherTexts_AreWorded()
        {
            Assert.AreEqual("With Nico", Strings.Get(Strings.Key.TogetherTitle, "Nico"));
            Assert.AreEqual("You both escaped!", Strings.Get(Strings.Key.TogetherEscaped));
            Assert.AreEqual("They caught Nico!", Strings.Get(Strings.Key.TogetherCaught, "Nico"));
            Assert.AreEqual("They shot Nico!", Strings.Get(Strings.Key.TogetherShot, "Nico"));
            Assert.AreEqual("Press \"Come\" to call Nico.", Strings.Get(Strings.Key.TogetherCall, "Nico"));
            Assert.AreEqual("\"Wait here\" makes Nico stay. \"Come\" calls him.", Strings.Get(Strings.Key.TogetherPress, "Nico"));
            Assert.AreEqual("Only Big Sam can open the heavy door. He must be your best friend.", Strings.Get(Strings.Key.HintDoorShut));
            Assert.AreEqual("Big Sam opened the heavy door. It is a short way.", Strings.Get(Strings.Key.HintDoorOpen));
            Assert.AreEqual("In all", Strings.Get(Strings.Key.RewardTotal));
            Assert.AreEqual("Escape with Nico", Strings.Get(Strings.Key.TogetherAsk, "Nico"));
            Assert.AreEqual("Let's go!", Strings.Get(Strings.Key.TogetherGo));
            Assert.AreEqual("Nico trusts you fully. Now he wants to escape with you.", Strings.Get(Strings.Key.TogetherNote, "Nico"));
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
