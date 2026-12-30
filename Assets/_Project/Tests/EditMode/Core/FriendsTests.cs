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
            Assert.AreEqual(Tom, sim.CoverFrom());
            sim.Cover();
            Assert.AreEqual((Tom, -1), (sim.CoverRoom, sim.CoverFrom()), "Nico does not trust him enough");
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
