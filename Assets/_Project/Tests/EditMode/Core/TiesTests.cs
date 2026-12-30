using System;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // What prisoners are to each other and what friends give: enemies, gossip, honest loans, favors, stories, protection and every skill.
    public class TiesTests
    {
        const float Dt = 0.05f;
        const int Nico = 1, Tom = 2, Slick = 3, Doc = 4, Sam = 5, Rookie = 7, Ed = 9;
        const string Laundry = JobCatalogue.Laundry;
        static readonly string[] Levels = { "level01" };

        sealed class Day : IDaySource
        {
            public int? Today { get; set; } = 100;
        }

        MemoryWardrobeStore store;
        EconomyDef def;
        Day day;

        [SetUp]
        public void Economy()
        {
            day = new Day();
            def = TestEconomy.Def();
            def.relations.rivals = new[] { new PairDef { a = "nico", b = "slick" } };
            def.relations.friends = new[] { new PairDef { a = "tom", b = "ed" } };
        }

        PlayerSave Load(string text)
        {
            store = new MemoryWardrobeStore { Text = text };
            return Again();
        }

        PlayerSave Again() => new PlayerSave(store, def, day);

        PrisonSim Sim(PlayerSave save) => new PrisonSim(new PrisonConfig { firstLetterSeconds = 100000f }, new StealthConfig(), 3, new OfferMaker(save, Levels, 3));

        [Test]
        public void HelpingOne_CostsHisEnemyTrust_ButNeverMakesHimAngry()
        {
            PlayerSave save = Load("1|trust=nico:2,slick:3");
            save.FinishJob(Laundry, Nico);
            Assert.AreEqual((3, 2), (Again().Trust.Of(Nico), Again().Trust.Of(Slick)));
            save.FinishJob(Laundry, Nico);
            save.FinishJob(Laundry, Nico);
            Assert.AreEqual(1, save.Trust.Of(Slick));
            save.FinishJob(Laundry, Slick);
            Assert.AreEqual((4, 2), (save.Trust.Of(Nico), save.Trust.Of(Slick)), "it goes both ways");
        }

        [Test]
        public void AnAngryEnemy_StaysAngry()
        {
            PlayerSave save = Load("1|trust=nico:2,slick:0");
            save.FinishJob(Laundry, Nico);
            Assert.IsTrue(save.Trust.Angry(Slick));
        }

        // Test numbers: a friend hears from trust 3 on, and praise lifts him to 2 at most.
        [Test]
        public void AGoodFriend_PraisesThePlayer_UpToALimit()
        {
            PlayerSave save = Load("1|trust=tom:1,ed:1");
            save.FinishJob(Laundry, Tom);
            Assert.AreEqual(1, save.Trust.Of(Ed), "Tom himself does not trust him enough yet");
            save.FinishJob(Laundry, Tom);
            save.FinishJob(Laundry, Tom);
            Assert.AreEqual(2, save.Trust.Of(Ed));
        }

        [Test]
        public void Praise_NeverOpensAnAngryMansDoor()
        {
            PlayerSave save = Load("1|trust=tom:3,ed:0");
            save.FinishJob(Laundry, Tom);
            Assert.AreEqual((4, 0), (save.Trust.Of(Tom), save.Trust.Of(Ed)));
        }

        [Test]
        public void WhoWasHelped_AndWhoMinded_IsRemembered()
        {
            PlayerSave save = Load("1|trust=nico:2,slick:3");
            save.FinishJob(Laundry, Nico);
            Assert.AreEqual((Nico, Slick), save.Rivalry);

            save = Load("1|trust=nico:2,slick:1");
            save.FinishJob(Laundry, Nico);
            Assert.AreEqual((0, 0), save.Rivalry, "his trust did not move");

            save = Load("1|trust=tom:3,ed:1");
            save.FinishJob(Laundry, Tom);
            Assert.AreEqual((Tom, Ed), save.Gossip);

            save = Load("1|trust=tom:3,ed:2");
            save.Disappoint(Tom);
            Assert.AreEqual((Tom, Ed), save.Gossip);
        }

        [Test]
        public void ABrokenPromise_IsHeardByHisFriend_WhoNeverGetsAngryForIt()
        {
            PlayerSave save = Load("1|trust=tom:3,ed:2");
            save.Disappoint(Tom);
            save.Disappoint(Tom);
            Assert.AreEqual((1, 1), (Again().Trust.Of(Tom), Again().Trust.Of(Ed)));
            Assert.AreEqual(1, save.Trust.Of(Nico), "nobody else hears");
        }

        [TestCase(0, 0.2f)]
        [TestCase(1, 0.2f)]
        [TestCase(3, 0.4f)]
        [TestCase(5, 0.6f)]
        public void Trust_MakesABorrowerMoreHonest(int trust, float share)
        {
            Assert.AreEqual(share, def.relations.PaysShare(0.2f, trust), 1e-4f);
        }

        [Test]
        public void AFavor_GivesAnItem_AndOwesOneFreeJob()
        {
            PlayerSave save = Load("1|money=cash:0|trust=ed:3");
            Assert.AreEqual(KitItem.Smoke, save.FavorFrom(Ed));
            Assert.IsTrue(save.TakeFavor(Ed));
            Assert.AreEqual((1, 1, true), (store.Saves, Again().Owned(KitItem.Smoke), Again().Ties.Owes(Ed)));
            Assert.IsNull(save.FavorFrom(Ed));
            Assert.IsFalse(save.TakeFavor(Ed));

            Assert.AreEqual(3, save.JobPay(Laundry, Nico), "only he works for nothing");
            Assert.AreEqual(0, save.FinishJob(Laundry, Ed));
            Assert.AreEqual((0, 4, false), (save.Money, save.Trust.Of(Ed), Again().Ties.Owes(Ed)));
            Assert.AreEqual(KitItem.Smoke, save.FavorFrom(Ed), "after the job he helps again");
        }

        [TestCase("ed:2", Ed)]
        [TestCase("nico:5", Nico)]
        [TestCase("ed:5", 0)]
        [TestCase("ed:5", -1)]
        public void NoFavor_WithoutTrustOrAGift(string trust, int room) => Assert.IsNull(Load("1|trust=" + trust).FavorFrom(room));

        [Test]
        public void NoFavor_WhenHisHandsAreFull() => Assert.IsNull(Load("1|money=cash:0,smoke:5|trust=ed:5").FavorFrom(Ed));

        [Test]
        public void AStory_IsToldOnce_AndItsWayLastsUntilAWin()
        {
            PlayerSave save = Load("1|trust=ed:3,tom:2");
            Assert.IsFalse(save.HasStory(Tom) || save.HearStory(Tom) || save.HasStory(0));
            Assert.IsTrue(save.HearStory(Ed));
            Assert.IsFalse(save.HasStory(Ed) || save.HearStory(Ed));
            Assert.AreEqual(1, Again().Ties.Ways);
            save.Win("level01", 0, new string[0]);
            Assert.AreEqual((0, true), (Again().Ties.Ways, Again().Ties.KnowsStory(Ed)));
        }

        [Test]
        public void CanTalk_NeedsAFavorOrAStory()
        {
            Assert.IsFalse(Load("1|trust=ed:2").CanTalk(Ed));
            PlayerSave save = Load("1|trust=ed:3");
            Assert.IsTrue(save.CanTalk(Ed));
            Assert.IsFalse(save.CanTalk(-1) || save.CanTalk(0));
            Assert.IsTrue(save.TakeFavor(Ed));
            Assert.IsTrue(save.CanTalk(Ed), "the story is left");
            Assert.IsTrue(save.HearStory(Ed));
            Assert.IsFalse(save.CanTalk(Ed));
        }

        [Test]
        public void OneWhoGoesAlong_CanAlwaysBeTalkedTo()
        {
            PlayerSave save = Load("1|trust=ed:4|ties=owe_ed:1,story_ed:1");
            Assert.AreEqual((false, true), (save.HasSomething(Ed), save.CanTalk(Ed)));
            save = Load("1|trust=ed:3");
            Assert.AreEqual((true, true), (save.HasSomething(Ed), save.CanTalk(Ed)));
            Assert.IsFalse(save.CanTalk(-1) || save.CanTalk(0));
        }

        [Test]
        public void AskingAboutTies_DoesNotAllocate()
        {
            PlayerSave save = Load("1|trust=ed:3|ties=guard:100,story_tom:1");
            bool any = save.CanTalk(Ed);
            Assert.AreEqual(0L, Allocations.During(() =>
            {
                for (int i = 0; i < 100; i++) any |= save.FavorFrom(Ed).HasValue | save.HasStory(Ed) | save.CanTalk(Ed) | save.Ties.Owes(Ed) | save.SettleProtection();
            }));
            Assert.IsTrue(any);
        }

        [Test]
        public void EveryPrisoner_HasAStory()
        {
            var stories = Enumerable.Range(1, PrisonMap.Rooms - 1).Select(Roster.Story).ToArray();
            CollectionAssert.AllItemsAreUnique(stories);
            CollectionAssert.AllItemsAreNotNull(stories);
        }

        [Test]
        public void Sam_AsksOnlyWhileSomebodyElseIsAngry()
        {
            Assert.IsFalse(Load("1").NeedsProtection);
            Assert.IsFalse(Load("1|trust=sam:0").NeedsProtection);
            PlayerSave save = Load("1|trust=nico:0");
            Assert.IsTrue(save.NeedsProtection);
            var letters = new Letters(new PrisonConfig(), new Rng(1), new OfferMaker(save, Levels, 1));
            Assert.IsFalse(letters.Ask(Doc, LetterKind.Protection));
            Assert.IsTrue(letters.Ask(Sam, LetterKind.Protection));
            Assert.AreEqual((LetterKind.Protection, 6), (letters.Offer(Sam).Kind, letters.Offer(Sam).Pay));
        }

        [Test]
        public void PaidProtection_KeepsTheSnitchQuiet_UntilTheNextDay()
        {
            PlayerSave save = Load("1|money=cash:7|trust=nico:0");
            PrisonSim sim = Sim(save);
            Assert.IsTrue(save.PayProtection());
            Assert.IsFalse(save.PayProtection());
            Assert.AreEqual((1, true), (Again().Money, Again().Protected));
            for (float t = 0f; t < 60f; t += Dt)
            {
                sim.Tick(Vec2.Zero, Dt);
                Assert.AreEqual(-1, sim.SnitchRoom);
            }
            day.Today = 101;
            Assert.IsFalse(save.Protected);
            for (float t = 0f; t < 60f && sim.SnitchRoom < 0; t += Dt) sim.Tick(Vec2.Zero, Dt);
            Assert.AreEqual(Nico, sim.SnitchRoom);
        }

        [Test]
        public void Protection_CanBeWorkedFor_AndNeedsMoneyOtherwise()
        {
            PlayerSave save = Load("1|money=cash:5|trust=nico:0");
            Assert.IsFalse(save.PayProtection());
            save.WorkForProtection();
            Assert.AreEqual((5, 2, true), (Again().Money, Again().Trust.Of(Sam), Again().Protected));
        }

        // He was told that his next job for him pays nothing, and this one was it.
        [Test]
        public void TheJobForProtection_AlsoPaysAFavorBack()
        {
            PlayerSave save = Load("1|trust=nico:0,sam:3|ties=owe_sam:1,owe_ed:1");
            save.WorkForProtection();
            Assert.AreEqual((false, true, true), (Again().Ties.Owes(Sam), Again().Ties.Owes(Ed), Again().Protected));
        }

        [Test]
        public void ProtectionOfAnUnknownDay_LastsThroughTheDayThatBecomesKnown()
        {
            PlayerSave save = Load("1|money=cash:9|trust=nico:0");
            day.Today = null;
            save.PayProtection();
            Assert.IsTrue(Again().Protected);

            day.Today = 100;
            Assert.IsTrue(save.SettleProtection());
            Assert.IsTrue(save.Protected && Again().Protected);
            StringAssert.Contains("guard:100", store.Text);

            day.Today = 101;
            Assert.IsTrue(save.SettleProtection());
            Assert.IsFalse(save.Protected);
            StringAssert.DoesNotContain("guard", store.Text);
        }

        [Test]
        public void AnOldProtection_IsForgottenOnceTheDayIsKnown()
        {
            PlayerSave save = Load("1|trust=nico:0|ties=guard:50");
            Assert.IsTrue(save.SettleProtection());
            StringAssert.DoesNotContain("guard", store.Text);
            int saves = store.Saves;
            Assert.IsFalse(save.SettleProtection());
            Assert.AreEqual(saves, store.Saves);
        }

        [Test]
        public void WithoutADay_ProtectionEndsWithTheNextWin()
        {
            PlayerSave save = Load("1|money=cash:9|trust=nico:0");
            day.Today = null;
            Assert.IsTrue(save.PayProtection());
            save.Win("level01", 0, new string[0]);
            Assert.IsFalse(save.Protected || Again().Protected);

            day.Today = 100;
            save = Load("1|money=cash:9|trust=nico:0");
            Assert.IsTrue(save.PayProtection());
            save.Win("level01", 0, new string[0]);
            Assert.IsTrue(save.Protected && Again().Protected, "a known day lasts to its end");
        }

        [Test]
        public void AfterANo_SamWaitsForTheNextWin()
        {
            PlayerSave save = Load("1|trust=nico:0,sam:3");
            Assert.IsTrue(save.NeedsProtection);
            save.RefuseProtection();
            Assert.IsFalse(save.NeedsProtection);
            save.Win("level01", 0, new string[0]);
            Assert.IsTrue(save.NeedsProtection);
        }

        [TestCase("nico:0", 6, true)]
        [TestCase("nico:0", 5, false)]
        [TestCase("nico:1", 6, false)]
        public void ProtectionCanBePaid_OnlyWhileHeOffersIt_WithTheMoney(string trust, int money, bool can) =>
            Assert.AreEqual(can, Load("1|money=cash:" + money + "|trust=" + trust).CanPayProtection);

        [Test]
        public void ANo_CostsTrust_ButNotTheLast()
        {
            PlayerSave save = Load("1|trust=nico:0,sam:2");
            save.RefuseProtection();
            save.RefuseProtection();
            Assert.AreEqual(1, Again().Trust.Of(Sam));
        }

        [Test]
        public void EverySkill_GivesWhatItSays()
        {
            SkillDef Of(string id, Action<SkillDef> set)
            {
                var skill = new SkillDef { id = id };
                set(skill);
                return skill;
            }
            def.relations.skills = new[]
            {
                Of("nico", s => s.stealPercent = 50), Of("tom", s => s.giftMore = 5), Of("red", s => s.envelopePercent = 40),
                Of("rookie", s => s.noises = 1), Of("chef", s => s.jobPercent = 100), Of("ed", s => s.doneMore = 2),
            };
            CollectionAssert.IsEmpty(def.Validate());
            PlayerSave none = Load("1");
            Assert.AreEqual((0, 0, 1, 2, 3), (none.StealPercent, none.EnvelopePercent, none.Noises, none.GiftPay(0), none.JobPay(Laundry)));
            PlayerSave all = Load("1|money=cash:0|trust=nico:4,tom:4,red:4,rookie:4,chef:4,ed:4");
            Assert.AreEqual((50, 40, 2, 7, 6), (all.StealPercent, all.EnvelopePercent, all.Noises, all.GiftPay(0), all.JobPay(Laundry)));
            Assert.IsTrue(all.TakeGift());
            Assert.AreEqual(7, all.Money);
            Assert.AreEqual((1, 3), (none.DoneTimes, all.DoneTimes));
            Assert.AreEqual((0, 0, 5, 100), (none.GiftMore, none.JobPercent, all.GiftMore, all.JobPercent));
            all.FinishJob(Laundry, Doc);
            Assert.AreEqual(3, all.Trust.Done);
        }

        [Test]
        public void ASkill_SaysWhoGivesIt()
        {
            def.relations.skills = new[] { new SkillDef { id = "nico", stealPercent = 50 } };
            Assert.AreEqual(Nico, Load("1|trust=nico:4").SkillFrom(s => s.stealPercent));
            Assert.AreEqual(0, Load("1|trust=nico:3").SkillFrom(s => s.stealPercent));
            Assert.AreEqual(0, Load("1|trust=nico:4").SkillFrom(s => s.hearts));
        }

        [Test]
        public void StartingRelationsOver_ForgetsTrustNotesAndTies()
        {
            PlayerSave save = Load("1|money=cash:9|trust=told:3,done:6,nico:0,slick:3,ed:4|ties=owe_ed:1,ways:2,guard:100");
            save.FinishJob(Laundry, Nico);
            int money = save.Money;
            save.ForgetRelations();
            foreach (PlayerSave now in new[] { save, Again() })
            {
                Assert.AreEqual((1, 1, 0), (now.Trust.Of(Nico), now.Trust.Of(Ed), now.Trust.Done));
                Assert.AreEqual((false, false, 0), (now.Trust.NeedsTelling, now.Trust.Told, now.Ties.Ways));
                Assert.IsFalse(now.Ties.Owes(Ed) || now.Protected);
                Assert.AreEqual(((0, 0), money), (now.Rivalry, now.Money));
            }
        }

        [Test]
        public void Rookie_LetsAFriendMakeNoiseTwice()
        {
            def.relations.skills = new[] { new SkillDef { id = "rookie", noises = 1 } };
            PrisonSim sim = Sim(Load("1|trust=rookie:4,ed:3"));
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(Ed, sim.CoverFrom());
                Assert.IsTrue(sim.Cover());
                for (float t = 0f; t < 60f && sim.Guard.State != OfficerState.Calm; t += Dt) sim.Tick(Vec2.Zero, Dt);
            }
            Assert.AreEqual(Rookie, sim.CoverFrom());
        }

        [Test]
        public void ThePlayerStandsBesideWhomHeReached()
        {
            PrisonSim sim = Sim(Load("1"));
            Assert.AreEqual(-1, sim.BesideRoom);
            int ticks = 0;
            PrisonWalker.WalkTo(sim, sim.Map.Door(0), ref ticks);
            PrisonWalker.WalkTo(sim, sim.Map.Spot(Nico), ref ticks);
            Assert.AreEqual((PrisonState.Walking, Nico), (sim.State, sim.BesideRoom));
        }

        [TestCase("owe_ed:x,ways,:3,guard:-4", 0)]
        [TestCase("ways:9999999", 10)]
        [TestCase("ways:3,ways:2", 2)]
        public void ADamagedPart_NeverThrows(string text, int ways)
        {
            PlayerSave save = Load("1|ties=" + text);
            Assert.AreEqual((ways, false, false), (save.Ties.Ways, save.Ties.Owes(Ed), save.Protected));
        }

        [Test]
        public void ATieOfANewerBuild_IsKept()
        {
            PlayerSave save = Load("1|trust=ed:3|ties=wedding_ghost:4");
            save.TakeFavor(Ed);
            StringAssert.Contains("|ties=wedding_ghost:4,owe_ed:1", store.Text);
        }

        [Test]
        public void BrokenTies_AreNamed()
        {
            RelationsDef r = def.relations;
            r.rivals = new[] { new PairDef { a = "nico", b = "nico" } };
            r.friends = null;
            r.gossipTrust = r.gossipMost = 0;
            r.honestShare = 2f;
            r.storyTrust = 0;
            r.favor.trust = 9;
            r.favor.gifts[0].item = "sword";
            r.protection.price = 0;
            r.skills = new[] { new SkillDef { id = "ed", hearts = 2, noises = -1 } };
            string problems = string.Join("\n", def.Validate());
            foreach (string part in new[] { "relations.rivals", "relations.friends is missing", "gossipTrust", "gossipMost", "honestShare", "storyTrust", "favor.trust", "'sword'", "protection.price", "'ed' gives nothing" })
                StringAssert.Contains(part, problems);
        }
    }
}
