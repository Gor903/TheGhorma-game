using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // Trust and the player's good name: how they move, what they pay, and what an angry prisoner does.
    public class TrustTests
    {
        const float Dt = 0.05f;
        const int Nico = 1;
        const int Tom = 2;
        const string Laundry = JobCatalogue.Laundry;
        const string CarriesTomsRadio = "1|money=cash:0|help=who:tom,what:radio,where:level01,pay:13,found:1";
        static readonly string[] Levels = { "level01" };

        MemoryWardrobeStore store;

        PlayerSave Load(string text)
        {
            store = new MemoryWardrobeStore { Text = text };
            return new PlayerSave(store, TestEconomy.Def());
        }

        PlayerSave Again() => new PlayerSave(store, TestEconomy.Def());

        static PrisonSim Sim(PlayerSave save) =>
            new PrisonSim(new PrisonConfig { firstLetterSeconds = 100000f }, new StealthConfig(), 3, new OfferMaker(save, Levels, 3));

        static void GoTo(PrisonSim sim, Vec2 to)
        {
            for (int i = 0; i < 4000 && sim.State == PrisonState.Walking; i++)
            {
                Vec2 way = to - sim.PlayerPosition;
                if (way.Length < 0.08f) return;
                sim.Tick(way * (0.5f / way.Length), Dt);
            }
        }

        static void CrossToNico(PrisonSim sim)
        {
            GoTo(sim, sim.Map.Door(0));
            GoTo(sim, sim.Map.Spot(Nico));
        }

        static void GetSeen(PrisonSim sim)
        {
            GoTo(sim, sim.Map.Door(0));
            var corridor = new Vec2(sim.Map.CorridorX, sim.PlayerPosition.Y);
            for (int i = 0; i < 4000 && sim.State == PrisonState.Walking; i++)
            {
                Vec2 way = corridor - sim.PlayerPosition;
                sim.Tick(way.Length < 0.08f ? Vec2.Zero : way * (0.5f / way.Length), Dt);
            }
            Assert.AreEqual(PrisonState.Seen, sim.State);
        }

        [Test]
        public void AJobForAPrisoner_RaisesHisTrustAlone_InTheSameWriteAsThePay()
        {
            PlayerSave save = Load("1|money=cash:0");
            Assert.AreEqual(3, save.FinishJob(Laundry, Nico));
            Assert.AreEqual(1, store.Saves);
            Assert.AreEqual((2, 1, 1), (Again().Trust.Of(Nico), Again().Trust.Of(Tom), Again().Trust.Done));
        }

        [Test]
        public void AJobFromTheList_MovesNoTrust()
        {
            PlayerSave save = Load("1|money=cash:0");
            save.FinishJob(Laundry);
            Assert.AreEqual(0, save.Trust.Done);
            StringAssert.DoesNotContain("trust=", store.Text);
        }

        [Test]
        public void BringingTheThing_RaisesTrust()
        {
            PlayerSave save = Load(CarriesTomsRadio);
            Assert.AreEqual(13, save.GiveThing());
            Assert.AreEqual((2, 1), (Again().Trust.Of(Tom), Again().Trust.Done));
            Assert.AreEqual(0, save.GiveThing());
            Assert.AreEqual(1, save.Trust.Done, "nothing to give, nothing gained");
        }

        [Test]
        public void Trust_StaysFromZeroToFive()
        {
            PlayerSave save = Load("1|trust=nico:5,tom:0");
            save.FinishJob(Laundry, Nico);
            save.Disappoint(Tom);
            Assert.AreEqual((5, 0), (save.Trust.Of(Nico), save.Trust.Of(Tom)));
            save.Disappoint(-1);
            save.Disappoint(0);
            Assert.IsFalse(save.Trust.Angry(0), "the player is never angry at himself");
        }

        // Test ranks: 2 jobs pay 20% more, 4 jobs 60% more.
        [TestCase(0, 7)]
        [TestCase(1, 7)]
        [TestCase(2, 8)]
        [TestCase(4, 11)]
        [TestCase(900, 11)]
        public void AGoodName_RaisesWhatPrisonersPay_AndNotTheJobsList(int done, int pay)
        {
            PlayerSave save = Load("1|trust=done:" + done);
            Assert.AreEqual(pay, save.JobPay("cooking", Nico));
            Assert.AreEqual(7, save.JobPay("cooking"));
            Assert.AreEqual(pay, save.FinishJob("cooking", Nico));
        }

        [Test]
        public void AGoodName_RaisesTheOfferedHelp_AndARestartKeepsIt()
        {
            PlayerSave save = Load("1|trust=done:4");
            var letters = new Letters(new PrisonConfig(), new Rng(1), new OfferMaker(save, Levels, 1));
            letters.Ask(Nico, LetterKind.Help);
            Offer offer = letters.Offer(Nico);
            Assert.That(offer.Pay, Is.InRange(19, 22));
            save.TakeRequest(Nico, offer);
            Assert.AreEqual(offer.Pay, Again().Help.Pay);
        }

        [Test]
        public void AnAngryPrisoner_NeverAsks()
        {
            PlayerSave save = Load("1|money=cash:500|trust=nico:0,slick:0");
            var letters = new Letters(new PrisonConfig { lettersAtOnce = 9 }, new Rng(5), new OfferMaker(save, Levels, 5));
            for (int i = 0; i < 40000; i++) letters.Tick(Dt, 0);
            Assert.AreEqual(7, letters.Count);
            Assert.IsFalse(letters.Open(Nico) || letters.Open(3));
            Assert.IsFalse(letters.Ask(Nico, LetterKind.Job));
        }

        [Test]
        public void AnAngryPrisoner_ThrowsThePlayerOut_ToWhereTheGuardCannotSeeHim()
        {
            PrisonSim sim = Sim(Load("1|trust=nico:0"));
            CrossToNico(sim);
            Assert.AreEqual((PrisonState.Unwelcome, Nico), (sim.State, sim.JobRoom));
            sim.Tick(new Vec2(1f, 0f), Dt);
            Assert.AreEqual(PrisonState.Unwelcome, sim.State);

            sim.ThrowOut();

            Assert.AreEqual(PrisonState.Walking, sim.State);
            Assert.IsTrue(sim.PlayerSafe);
            sim.Tick(Vec2.Zero, Dt);
            Assert.AreEqual(PrisonState.Walking, sim.State, "not again while he stands at the door");
            GoTo(sim, sim.Map.Spot(Nico));
            Assert.AreEqual(PrisonState.Unwelcome, sim.State, "but every time he comes back in");
        }

        [Test]
        public void AFinishedFreeJob_FromUnwelcome_LetsHimStay()
        {
            PrisonSim sim = Sim(Load("1|trust=nico:0"));
            CrossToNico(sim);
            Assert.AreEqual(PrisonState.Unwelcome, sim.State);
            Vec2 at = sim.PlayerPosition;

            sim.EndJob(true);

            Assert.AreEqual(PrisonState.Walking, sim.State);
            Assert.AreEqual(at, sim.PlayerPosition);
            Assert.AreEqual(-1, sim.JobRoom);
            sim.Tick(Vec2.Zero, Dt);
            Assert.AreEqual(PrisonState.Walking, sim.State, "he lets him stay");
        }

        [Test]
        public void AFreeJobGivenUp_ThrowsHimOut()
        {
            PrisonSim sim = Sim(Load("1|trust=nico:0"));
            CrossToNico(sim);

            sim.EndJob(false);

            Assert.AreEqual(sim.Map.Door(Nico), sim.PlayerPosition);
            Assert.AreEqual(PrisonState.Walking, sim.State);
        }

        [Test]
        public void AFreeJob_LeavesHisOpenRequest()
        {
            PlayerSave save = Load("1");
            PrisonSim sim = Sim(save);
            sim.Letters.Ask(Nico, LetterKind.Job);
            save.Disappoint(Nico);
            CrossToNico(sim);
            Assert.AreEqual(PrisonState.Unwelcome, sim.State);

            sim.EndJob(true);

            Assert.AreEqual(PrisonState.Walking, sim.State);
            Assert.IsTrue(sim.Letters.Open(Nico));
        }

        [Test]
        public void AGift_MakesPeace_AndHeMayStay()
        {
            PlayerSave save = Load("1|money=cash:10|trust=nico:0");
            PrisonSim sim = Sim(save);
            CrossToNico(sim);
            Assert.IsTrue(save.MakePeace(Nico));
            sim.MakePeace();
            sim.Tick(Vec2.Zero, Dt);
            Assert.AreEqual(PrisonState.Walking, sim.State);
            Assert.AreEqual((2, 1, 0), (Again().Money, Again().Trust.Of(Nico), Again().Trust.Done));
            Assert.IsFalse(save.MakePeace(Nico), "he is not angry any more");
            Assert.AreEqual(1, store.Saves);
        }

        [Test]
        public void WithoutMoney_AJobForNothingMakesPeace()
        {
            PlayerSave save = Load("1|money=cash:7|trust=nico:0");
            Assert.IsFalse(save.CanMakePeace(Nico) || save.MakePeace(Nico));
            Assert.AreEqual(0, save.FinishJob(Laundry, Nico));
            Assert.AreEqual((7, 1), (save.Money, save.Trust.Of(Nico)));
            CollectionAssert.AreEqual(new[] { 3, 3, 1 }, Enumerable.Range(0, 3).Select(_ => save.FinishJob(Laundry)), "it used up no full pay");
        }

        [Test]
        public void HisOwnThing_IsWelcomeEvenWhenHeIsAngry()
        {
            PlayerSave save = Load("1|trust=nico:0|help=who:nico,what:radio,where:level01,pay:13,found:1");
            PrisonSim sim = Sim(save);
            CrossToNico(sim);
            Assert.AreEqual(PrisonState.Bringing, sim.State);
            save.GiveThing();
            Assert.AreEqual(1, save.Trust.Of(Nico));
        }

        [Test]
        public void BeingSeen_LetsDownWhoseRequestItCost()
        {
            PrisonSim sim = Sim(Load("1"));
            sim.Letters.Ask(Nico, LetterKind.Job);
            GetSeen(sim);
            Assert.AreEqual((Nico, Nico), (sim.LostRoom, sim.LetDownRoom));
        }

        [Test]
        public void BeingSeen_WithAThing_LetsDownItsOwner_NotTheOneWhoAsked()
        {
            PrisonSim sim = Sim(Load(CarriesTomsRadio));
            sim.Letters.Ask(Nico, LetterKind.Job);
            GetSeen(sim);
            Assert.AreEqual((-1, Tom), (sim.LostRoom, sim.LetDownRoom));
            Assert.IsTrue(sim.Letters.Open(Nico), "one prisoner pays for it, not two");
        }

        [Test]
        public void BeingSeen_WithNoErrand_LetsNobodyDown()
        {
            PrisonSim sim = Sim(Load("1"));
            GetSeen(sim);
            Assert.AreEqual(-1, sim.LetDownRoom);
        }

        [Test]
        public void WhatWasTold_IsKeptPerNote()
        {
            PlayerSave save = Load("1|trust=told:1,nico:3");
            Assert.AreEqual((true, false), (save.Trust.Knows(HomeNote.Trust), save.Trust.Knows(HomeNote.Snitch)));
            save.Tell(HomeNote.Snitch);
            save.Tell(HomeNote.Snitch);
            Assert.AreEqual(1, store.Saves);
            StringAssert.Contains("told:3", store.Text);
            Assert.AreEqual((true, true, false), (Again().Trust.Knows(HomeNote.Trust), Again().Trust.Knows(HomeNote.Snitch), Again().Trust.Knows(HomeNote.Cover)));
        }

        [Test]
        public void ToldBitsOfANewerBuild_AreKept()
        {
            PlayerSave save = Load("1|trust=told:65,nico:3");
            save.Tell(HomeNote.Cover);
            StringAssert.Contains("told:69", store.Text);
        }

        [Test]
        public void AnOldSave_HasReadNothingNew()
        {
            PlayerSave save = Load("1|trust=told:1,ed:4");
            Assert.AreEqual(
                (true, false, false, false, false),
                (save.Trust.Knows(HomeNote.Trust), save.Trust.Knows(HomeNote.Snitch), save.Trust.Knows(HomeNote.Cover), save.Trust.Knows(HomeNote.Hearts), save.Trust.Knows(HomeNote.Cheaper)));
        }

        [Test]
        public void WhatTrustIs_IsToldOnce()
        {
            PlayerSave save = Load("1|trust=done:4,nico:3");
            Assert.IsFalse(save.Trust.Told);
            save.TellOfTrust();
            save.TellOfTrust();
            Assert.AreEqual(1, store.Saves);
            Assert.AreEqual((true, 4, 3), (Again().Trust.Told, Again().Trust.Done, Again().Trust.Of(Nico)));
        }

        [TestCase("1", false)]
        [TestCase("1|trust=done:1", true)]
        [TestCase("1|trust=nico:3", true)]
        [TestCase("1|trust=nico:1", true)]
        [TestCase("1|trust=told:1,done:4,nico:3", false)]
        [TestCase("1|trust=done:6,nico:3,rookie:2,doc:2,red:1,sam:3,chef:0,ed:3", true)]
        public void TrustIsExplained_OnceItHasMoved(string saved, bool wanted)
        {
            Assert.AreEqual(wanted, Load(saved).Trust.NeedsTelling);
        }

        [Test]
        public void TrustBackAtTheStart_StillNeedsTelling()
        {
            PlayerSave save = Load("1|money=cash:10");
            save.FinishJob(Laundry, 0);
            Assert.IsFalse(save.Trust.NeedsTelling, "a job for himself moves no one's trust");
            save.Disappoint(Nico);
            Assert.IsTrue(save.Trust.NeedsTelling);
            Assert.IsTrue(save.MakePeace(Nico));
            Assert.AreEqual(1, save.Trust.Of(Nico));
            Assert.IsTrue(save.Trust.NeedsTelling, "trust back at the start is not trust that never moved");
            save.TellOfTrust();
            Assert.IsFalse(save.Trust.NeedsTelling);
            Assert.IsFalse(Again().Trust.NeedsTelling);
        }

        [Test]
        public void TheHint_NamesTheProtector_ThenTheAngry_ThenWhoWaitsForAJob()
        {
            const string owed = "|ties=owe_nico:1";
            Assert.AreEqual("You owe Nico one free job", HomeHint.Of(Load("1" + owed), Levels));
            Assert.AreEqual("Old Tom is angry. Go to his cell and make peace", HomeHint.Of(Load("1|trust=tom:0" + owed), Levels));
            Assert.AreEqual("Big Sam keeps them quiet for now", HomeHint.Of(Load("1|trust=tom:0" + owed + ",guard:0"), Levels));
            Assert.AreEqual("Bring the radio to Old Tom", HomeHint.Of(Load(CarriesTomsRadio + owed + ",guard:0"), Levels));
        }

        [Test]
        public void TheHint_NamesWhoIsAngry()
        {
            Assert.AreEqual("Old Tom is angry. Go to his cell and make peace", HomeHint.Of(Load("1|trust=tom:0"), Levels));
            Assert.AreEqual("Bring the radio to Old Tom", HomeHint.Of(Load(CarriesTomsRadio + "|trust=nico:0"), Levels));
        }

        [TestCase("nico:x,tom,:3,done:-4", 1, 0)]
        [TestCase("nico:99,done:7", 5, 7)]
        [TestCase("nico:0,nico:3", 3, 0)]
        [TestCase("done:2,done:9,done:3", 1, 9)]
        public void ADamagedPart_NeverThrows_AndNeverLocksADoor(string text, int trust, int done)
        {
            PlayerSave save = Load("1|trust=" + text);
            Assert.AreEqual((trust, done), (save.Trust.Of(Nico), save.Trust.Done));
        }

        [Test]
        public void APrisonerOfANewerBuild_IsKept()
        {
            PlayerSave save = Load("1|trust=ghost:4,nico:3|future=x");
            save.Disappoint(Nico);
            StringAssert.Contains("|trust=ghost:4,nico:2|", store.Text);
            StringAssert.EndsWith("|future=x", store.Text);
        }

        [Test]
        public void BrokenRelations_AreNamed()
        {
            EconomyDef def = TestEconomy.Def();
            def.relations.startTrust = 0;
            def.relations.peacePrice = 0;
            def.relations.peaceJob = "nope";
            def.relations.ranks[1].jobs = def.relations.ranks[0].jobs;
            string problems = string.Join("\n", def.Validate());
            foreach (string part in new[] { "relations.startTrust", "relations.peacePrice", "relations.peaceJob", "relations.ranks" }) StringAssert.Contains(part, problems);
            def.relations = null;
            StringAssert.Contains("relations is missing", string.Join("\n", def.Validate()));
        }
    }
}
