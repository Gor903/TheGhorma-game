using System;
using System.Collections.Generic;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // What prisoners do on their own: the angry one who tells the guard, the friend who draws him away, and what the best friends give.
    public class FriendsTests
    {
        const float Dt = 0.05f;
        const int Nico = 1;
        const int Tom = 2;
        const int Slick = 3;
        const int Doc = 4;
        const int Ed = 9;
        static readonly string[] Levels = { "level01" };

        static PlayerSave Load(string text) => new PlayerSave(new MemoryWardrobeStore { Text = text }, TestEconomy.Def());

        static PrisonSim Sim(PlayerSave save) =>
            new PrisonSim(new PrisonConfig { firstLetterSeconds = 100000f }, new StealthConfig(), 3, new OfferMaker(save, Levels, 3));

        static float RestUntil(PrisonSim sim, System.Func<bool> done, float most = 120f)
        {
            float t = 0f;
            for (; t < most && !done(); t += Dt) sim.Tick(Vec2.Zero, Dt);
            return t;
        }

        static float ToDoor(PrisonSim sim, int room) => Vec2.Distance(sim.Guard.Pose.Position, sim.Map.Front(room));

        [Test]
        public void AnAngryPrisoner_CallsTheGuardToThePlayersCell_ForAWhile()
        {
            PrisonSim sim = Sim(Load("1|trust=slick:0"));
            float called = RestUntil(sim, () => sim.SnitchRoom == Slick);
            Assert.AreEqual(2f, called, 0.11f);
            RestUntil(sim, () => ToDoor(sim, 0) < 0.01f);
            Assert.IsTrue(sim.Guard.OnlyHeard);
            Assert.AreEqual(5f, RestUntil(sim, () => sim.Guard.State != OfficerState.Suspicious), 0.3f);
            Assert.AreEqual(-1, sim.SnitchRoom);
            Assert.AreEqual(PrisonState.Walking, sim.State, "in his cell he is safe");
        }

        [Test]
        public void TheSnitch_TellsAgain_ButOnlyAfterTheGuardWalkedHisRound()
        {
            PrisonSim sim = Sim(Load("1|trust=slick:0"));
            RestUntil(sim, () => sim.SnitchRoom == Slick);
            RestUntil(sim, () => sim.Guard.State == OfficerState.Calm);
            Assert.AreEqual(9f, RestUntil(sim, () => sim.SnitchRoom == Slick), 0.2f);
        }

        [Test]
        public void NobodyTells_WhenNobodyIsAngry_OrAfterPeace()
        {
            PlayerSave save = Load("1|money=cash:50|trust=slick:0");
            PrisonSim angry = Sim(save);
            save.MakePeace(Slick);
            foreach (PrisonSim sim in new[] { angry, Sim(Load("1")) })
            {
                RestUntil(sim, () => sim.Guard.State != OfficerState.Calm, 60f);
                Assert.AreEqual((OfficerState.Calm, -1), (sim.Guard.State, sim.SnitchRoom));
            }
        }

        [Test]
        public void NobodyTells_WhileThePlayerIsOutOfHisCell()
        {
            PrisonSim sim = Sim(Load("1|trust=slick:0"));
            int ticks = 0;
            Assert.IsTrue(PrisonWalker.WalkTo(sim, sim.Map.Door(0), ref ticks));
            Assert.IsTrue(PrisonWalker.WalkTo(sim, sim.Map.Door(Nico), ref ticks));
            sim.Tick(Vec2.Zero, Dt);
            RestUntil(sim, () => sim.Guard.State != OfficerState.Calm, 40f);
            Assert.AreEqual((OfficerState.Calm, PrisonState.Walking), (sim.Guard.State, sim.State));
        }

        [Test]
        public void TheSnitch_WaitsUntilTheGuardIsFarFromThePlayersDoor()
        {
            PlayerSave save = Load("1");
            PrisonSim sim = Sim(save);
            float last = sim.Guard.Pose.Position.Y;
            RestUntil(sim, () =>
            {
                float y = sim.Guard.Pose.Position.Y;
                bool up = y > last;
                last = y;
                return y > 14f && up;
            });
            save.Disappoint(Slick);
            RestUntil(sim, () => sim.SnitchRoom == Slick);
            Assert.AreEqual(Slick, sim.SnitchRoom);
            Assert.GreaterOrEqual(Math.Abs(sim.Guard.Pose.Position.Y - sim.Map.Front(0).Y), 7f);
        }

        [Test]
        public void TheOneWhoseThingHeCarries_DoesNotTell()
        {
            PrisonSim sim = Sim(Load("1|trust=slick:0|help=who:slick,what:radio,where:level01,pay:13,found:1"));
            RestUntil(sim, () => sim.Guard.State != OfficerState.Calm, 60f);
            Assert.AreEqual((OfficerState.Calm, -1), (sim.Guard.State, sim.SnitchRoom));
        }

        [Test]
        public void Peace_EndsTheSnitching()
        {
            PlayerSave save = Load("1|money=cash:50|trust=slick:0");
            PrisonSim sim = Sim(save);
            RestUntil(sim, () => sim.SnitchRoom == Slick);
            Assert.AreEqual(Slick, sim.SnitchRoom);
            Assert.IsTrue(save.MakePeace(Slick));
            sim.Tick(Vec2.Zero, Dt);
            Assert.AreEqual(-1, sim.SnitchRoom);
        }

        [Test]
        public void AFriend_DrawsTheGuardToHisDoor_Once()
        {
            PrisonSim sim = Sim(Load("1|trust=ed:3"));
            Assert.AreEqual(Ed, sim.CoverFrom());
            Assert.IsTrue(sim.Cover());
            Assert.AreEqual(Ed, sim.CoverRoom);
            RestUntil(sim, () => ToDoor(sim, Ed) < 0.01f);
            Assert.AreEqual(6f, RestUntil(sim, () => sim.Guard.State != OfficerState.Suspicious), 0.3f);
            Assert.AreEqual((-1, -1), (sim.CoverRoom, sim.CoverFrom()));
            Assert.IsFalse(sim.Cover());

            sim.ReturnHome();
            Assert.AreEqual(Ed, sim.CoverFrom(), "after a level he can do it again");
        }

        [Test]
        public void TheFurthestFriendHelps_AndThenTheNext()
        {
            PrisonSim sim = Sim(Load("1|trust=ed:3,tom:5,nico:2"));
            Assert.AreEqual(Ed, sim.CoverFrom());
            sim.Cover();
            RestUntil(sim, () => sim.CoverRoom == -1);
            Assert.AreEqual(Tom, sim.CoverFrom());
            sim.Cover();
            Assert.AreEqual((Tom, -1), (sim.CoverRoom, sim.CoverFrom()), "Nico does not trust him enough");
        }

        [Test]
        public void AFriendAcrossTheCorridor_IsNotAsked()
        {
            Assert.AreEqual(-1, Sim(Load("1|trust=nico:5")).CoverFrom());
            Assert.AreEqual(Tom, Sim(Load("1|trust=nico:5,tom:3")).CoverFrom());
        }

        [Test]
        public void ASecondPress_SpendsNobody()
        {
            PrisonSim sim = Sim(Load("1|trust=ed:3,tom:5"));
            Assert.IsTrue(sim.Cover());
            Assert.AreEqual(-1, sim.CoverFrom());
            Assert.IsFalse(sim.Cover());
            RestUntil(sim, () => sim.CoverRoom == -1);
            Assert.AreEqual(Tom, sim.CoverFrom());
        }

        [Test]
        public void InTheCorridor_NoFriendCallsTheGuardThroughHim()
        {
            PrisonSim sim = Sim(Load("1|trust=ed:3"));
            int ticks = 0;
            Assert.IsTrue(PrisonWalker.WalkTo(sim, sim.Map.Door(0), ref ticks));
            Assert.IsTrue(PrisonWalker.WalkTo(sim, new Vec2(sim.Map.CorridorX, sim.Map.Front(0).Y), ref ticks));
            Assert.IsTrue(PrisonWalker.WalkTo(sim, new Vec2(sim.Map.CorridorX, sim.Map.Front(2).Y), ref ticks));
            Assert.IsTrue(PrisonWalker.WalkTo(sim, sim.Map.Door(2), ref ticks));
            RestUntil(sim, () => sim.Guard.Pose.Position.Y > 18f);
            Assert.AreEqual(Ed, sim.CoverFrom(), "in a doorway he is safe, and Ed is the way he walks away");
            Assert.IsTrue(PrisonWalker.WalkTo(sim, new Vec2(sim.Map.CorridorX, sim.Map.Front(2).Y), ref ticks));
            Assert.AreEqual(-1, sim.CoverFrom(), "Ed is past the guard, so the noise would bring him through the player");
        }

        [Test]
        public void InTheCorridor_NoFriendBringsTheGuardNearer()
        {
            foreach ((string trust, int inCell, int outside) in new[] { ("slick:3", Slick, -1), ("slick:3,ed:3", Ed, Ed) })
            {
                PrisonSim sim = Sim(Load("1|trust=" + trust));
                RestUntil(sim, () => sim.Guard.Pose.Position.Y < 9f);
                Assert.AreEqual(inCell, sim.CoverFrom(), "in his cell the furthest friend helps: " + trust);
                int ticks = 0;
                Assert.IsTrue(PrisonWalker.WalkTo(sim, sim.Map.Door(0), ref ticks));
                Assert.IsTrue(PrisonWalker.WalkTo(sim, sim.Map.Front(0), ref ticks));
                float guard = sim.Guard.Pose.Position.Y;
                Assert.That(guard, Is.InRange(sim.Map.Front(Ed).Y, sim.Map.Front(Slick).Y), "the guard is past Slick and not past Ed");
                Assert.AreEqual(outside, sim.CoverFrom(), trust);
            }
        }

        [Test]
        public void AGlimpse_EndsTheCover()
        {
            PrisonSim sim = Sim(Load("1|trust=ed:3"));
            int ticks = 0;
            Assert.IsTrue(PrisonWalker.WalkTo(sim, sim.Map.Door(0), ref ticks));
            Assert.IsTrue(PrisonWalker.WalkTo(sim, new Vec2(sim.Map.CorridorX, sim.Map.Front(0).Y), ref ticks));
            Assert.IsTrue(PrisonWalker.WalkTo(sim, new Vec2(sim.Map.CorridorX, sim.Map.Front(2).Y), ref ticks));
            Assert.IsTrue(PrisonWalker.WalkTo(sim, sim.Map.Door(2), ref ticks));
            RestUntil(sim, () => sim.Guard.Pose.Position.Y > 18f);
            Assert.IsTrue(sim.Cover());
            RestUntil(sim, () => sim.Guard.Pose.Position.Y - sim.Map.Front(2).Y < 3f);
            Assert.AreEqual((true, Ed), (sim.Guard.OnlyHeard, sim.CoverRoom), "on his way to Ed, past the player's doorway");

            // A step out of the doorway, only until he sees it.
            for (int i = 0; i < 20 && sim.Guard.OnlyHeard; i++) sim.Tick(new Vec2(0.5f, 0f), Dt);

            Assert.AreEqual((OfficerState.Suspicious, false, PrisonState.Walking), (sim.Guard.State, sim.Guard.OnlyHeard, sim.State), "a glimpse, not an alert");
            Assert.AreEqual(-1, sim.CoverRoom);
        }

        [Test]
        public void AFriendsNoise_EndsTheSnitching()
        {
            PrisonSim sim = Sim(Load("1|trust=slick:0,ed:3"));
            RestUntil(sim, () => sim.SnitchRoom == Slick);
            Assert.IsTrue(sim.Cover());
            Assert.AreEqual((-1, Ed), (sim.SnitchRoom, sim.CoverRoom));
            RestUntil(sim, () => ToDoor(sim, Ed) < 0.01f);
            Assert.Less(ToDoor(sim, Ed), 0.01f);
        }

        [Test]
        public void BeingSeen_GivesNoNoiseBack()
        {
            PrisonSim sim = Sim(Load("1|trust=ed:3"));
            sim.Cover();
            int ticks = 0;
            PrisonWalker.WalkTo(sim, new Vec2(sim.Map.CorridorX, sim.Map.Door(0).Y), ref ticks);
            RestUntil(sim, () => sim.State == PrisonState.Seen);
            Assert.AreEqual(PrisonState.Seen, sim.State);
            sim.Continue();
            Assert.AreEqual((-1, -1), (sim.CoverRoom, sim.CoverFrom()));
        }

        [Test]
        public void WithNoSave_NobodyTellsOrCovers()
        {
            var sim = new PrisonSim(new PrisonConfig(), new StealthConfig(), 3);
            RestUntil(sim, () => sim.Guard.State != OfficerState.Calm, 40f);
            Assert.AreEqual((OfficerState.Calm, -1), (sim.Guard.State, sim.CoverFrom()));
        }

        [TestCase(3, 0)]
        [TestCase(4, 2)]
        [TestCase(5, 2)]
        public void Doc_GivesHearts(int trust, int hearts)
        {
            PlayerSave save = Load("1|trust=doc:" + trust);
            Assert.AreEqual((hearts, hearts > 0), (save.ExtraHearts, save.HasSkill(Doc)));
        }

        // The knife is 13 and the smoke can 3; 30% off is 9.1 and 2.1.
        [Test]
        public void Slick_MakesItemsCheaper_AtTheMomentHeTrustsEnough()
        {
            PlayerSave save = Load("1|money=cash:9|trust=slick:3");
            Assert.AreEqual((13, false), (save.Price(KitItem.Knife), save.CanBuy(KitItem.Knife)));
            save.FinishJob(JobCatalogue.Laundry, Slick);
            Assert.AreEqual(9, new KitModel(save).Price(KitItem.Knife));
            int before = save.Money;
            Assert.IsTrue(save.Buy(KitItem.Knife));
            Assert.AreEqual(before - 9, save.Money);
        }

        [Test]
        public void Slick_AlsoLowersWhatALevelStillNeeds()
        {
            var needs = new List<NeedDef> { new NeedDef { id = "knife", count = 2 } };
            PlayerSave save = Load("1|money=cash:18|trust=slick:4");
            Assert.AreEqual(18, save.MissingPrice(needs));
            Assert.IsTrue(save.BuyMissing(needs));
            Assert.AreEqual((0, 2), (save.Money, save.Owned(KitItem.Knife)));
        }

        [Test]
        public void APrisonerWithNoSkill_GivesNone()
        {
            PlayerSave save = Load("1|trust=nico:5,tom:5");
            Assert.AreEqual((0, false), (save.ExtraHearts, save.HasSkill(Nico)));
            Assert.AreEqual(13, save.Price(KitItem.Knife));
        }

        [Test]
        public void TheGiver_IsNamed_OnlyWhileHeGives()
        {
            PlayerSave both = Load("1|trust=doc:4,slick:4");
            Assert.AreEqual((Doc, Slick, 30), (both.HeartsFrom, both.DiscountFrom, both.PercentOff));
            PlayerSave neither = Load("1|trust=doc:3,slick:3");
            Assert.AreEqual((0, 0, 0), (neither.HeartsFrom, neither.DiscountFrom, neither.PercentOff));

            PlayerSave save = Load("1|trust=doc:4");
            save.Disappoint(Doc);
            Assert.AreEqual(0, save.HeartsFrom);
            save.FinishJob(JobCatalogue.Laundry, Doc);
            Assert.AreEqual(Doc, save.HeartsFrom);
        }

        [Test]
        public void Befriend_OnlyRaises()
        {
            var store = new MemoryWardrobeStore { Text = "1" };
            var save = new PlayerSave(store, TestEconomy.Def());
            save.Befriend(Ed, 4);
            Assert.AreEqual((4, 1), (save.Trust.Of(Ed), store.Saves));
            save.Befriend(Ed, 2);
            Assert.AreEqual(4, save.Trust.Of(Ed));
            save.Befriend(Ed, 9);
            Assert.AreEqual(TrustRecord.Most, save.Trust.Of(Ed));
        }

        [Test]
        public void BrokenNumbers_AreNamed()
        {
            EconomyDef def = TestEconomy.Def();
            def.relations.snitch.holdSeconds = 0f;
            def.relations.cover.trust = 1;
            def.relations.skillTrust = 6;
            def.relations.skills = new[] { new SkillDef { id = "ghost", percentOff = 100 }, new SkillDef { id = "doc" } };
            string problems = string.Join("\n", def.Validate());
            foreach (string part in new[] { "relations.snitch", "relations.cover.trust", "relations.skillTrust", "'ghost'", "'doc' gives nothing", "100 or more" })
                StringAssert.Contains(part, problems);
            def.relations.snitch = null;
            def.relations.cover = null;
            def.relations.skills = null;
            problems = string.Join("\n", def.Validate());
            foreach (string part in new[] { "snitch is missing", "cover is missing", "skills is missing" }) StringAssert.Contains(part, problems);
        }
    }
}
