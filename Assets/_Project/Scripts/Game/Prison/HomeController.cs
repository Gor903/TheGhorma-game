using System;
using System.Collections.Generic;
using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // Owns the prison home, its screens and the job in progress; the game controller only switches between home and a level.
    public sealed class HomeController : MonoBehaviour
    {
        sealed class SkillNote
        {
            public HomeNote Note;
            public string Key;
            public Func<SkillDef, int> Of;
            public Func<PlayerSave, int> Number;
        }

        static readonly string[] NoLevels = new string[0];

        // The order they are told in.
        static readonly SkillNote[] SkillNotes =
        {
            new SkillNote { Note = HomeNote.Stealing, Key = Strings.Key.SkillSteal, Of = s => s.stealPercent, Number = p => p.StealPercent },
            new SkillNote { Note = HomeNote.Gift, Key = Strings.Key.SkillGift, Of = s => s.giftMore, Number = p => p.GiftMore },
            new SkillNote { Note = HomeNote.JobPay, Key = Strings.Key.SkillJobs, Of = s => s.jobPercent, Number = p => p.JobPercent },
            new SkillNote { Note = HomeNote.Noise, Key = Strings.Key.SkillNoise, Of = s => s.noises, Number = p => p.Noises },
            new SkillNote { Note = HomeNote.Name, Key = Strings.Key.SkillName, Of = s => s.doneMore, Number = p => p.DoneTimes },
            new SkillNote { Note = HomeNote.Envelope, Key = Strings.Key.SkillEnvelope, Of = s => s.envelopePercent, Number = p => p.EnvelopePercent },
            new SkillNote { Note = HomeNote.Doors, Key = Strings.Key.SkillDoors, Of = s => s.doors, Number = p => 0 },
        };

        [SerializeField] HiddenConfig config;
        [SerializeField] PrisonView prisonView;
        [SerializeField] HomeScreen screen;
        [SerializeField] LevelsScreen levels;
        [SerializeField] JobsScreen jobs;
        // One for every job that is ready.
        [SerializeField] JobScreen[] jobScreens;
        [SerializeField] GiftScreen gift;
        [SerializeField] HelpScreen help;
        [SerializeField] LoanScreen loan;
        [SerializeField] PeaceScreen peace;
        [SerializeField] OutcomeScreen outcome;

        // Made here, since the scene has no such screen.
        FriendScreen friend;
        PlayerSave save;
        Rng seeds;
        Look look = Look.Default;
        bool open;
        bool boundOnce;
        LevelList list;
        // The jobs were opened from the level list, which waits under them.
        bool levelsWait;
        // The job runs for a prisoner who asked, or from the list, which then waits and comes back.
        bool fromPrisoner;
        bool listWaits;
        // That job is for nothing, to make an angry prisoner let the player in again.
        bool forPeace;
        // That job is for nothing, so that nobody tells the guard today.
        bool forProtection;
        // The shield and the hint say that nobody tells.
        bool shownGuard;
        // The job in progress, or null.
        JobScreen job;
        // How long home has gone without a known day, which the bed waits out before it says there is no internet.
        float unknownFor;
        // The trust the screen and the prison show for each room, or -1 before the first look.
        readonly int[] shownTrust = new int[PrisonMap.Rooms];
        // The note that is open or was read last.
        HomeNote telling;
        // Free time since a note was read.
        float sinceNote;
        // One note about what a friend gives was said on this visit, which is enough.
        bool extraTold;

        // The place in the list of the level he starts, from 0.
        public event Action<int> LevelRequested;
        // The room of the prisoner he escapes with.
        public event Action<int> TogetherRequested;
        public event Action KitRequested;
        public event Action ShopRequested;
        public event Action MoneyRequested;

        public bool IsOpen => open;
        public PrisonSim Sim { get; private set; }
        // The last job started.
        public JobTask Task { get; private set; }
        public LaundrySort Sort => Task as LaundrySort;
        public Look Look => look;
        public PrisonView View => prisonView;
        public HomeScreen Screen => screen;
        public LevelsScreen Levels => levels;
        public JobsScreen Jobs => jobs;
        public LaundryScreen Laundry => (LaundryScreen)JobScreenOf(JobCatalogue.Laundry);
        // The screen of the job in progress, or null.
        public JobScreen Job => job;
        public GiftScreen Gift => gift;
        public HelpScreen Help => help;
        public LoanScreen Loan => loan;
        public PeaceScreen Peace => peace;
        public OutcomeScreen Outcome => outcome;
        public FriendScreen Friend => friend;
        public bool Blocked => levels.IsOpen || jobs.IsOpen || job != null || gift.IsOpen || help.IsOpen || loan.IsOpen || peace.IsOpen || outcome.IsOpen || friend != null && friend.IsOpen || screen.NoteOpen;
        // Set by the game: true while a screen of its own, such as the shop, lies over the prison.
        public Func<bool> Covered { get; set; }
        // Set by the game: true while money is on sale, which is when the level list may lead to the shop.
        public Func<bool> MoneyOnSale
        {
            get => levels.MoneyOnSale;
            set => levels.MoneyOnSale = value;
        }

        bool Free => CanLeave && !(Covered != null && Covered());

        public bool CanLeave => open && Sim.State == PrisonState.Walking && !Blocked;

        public JobScreen JobScreenOf(string id)
        {
            foreach (JobScreen one in jobScreens)
                if (one.Job == id) return one;
            throw new ArgumentOutOfRangeException(nameof(id), id, "No screen for this job.");
        }

        // Without a list there is no level to choose and nobody asks for a thing from one.
        public void Bind(PlayerSave playerSave, IDaySource days, ulong seed, LevelList levelList = null)
        {
            Close();
            if (boundOnce) Unhook();
            boundOnce = true;
            save = playerSave;
            list = levelList;
            save.KeepHelpIn(ThingLevelIds);
            seeds = new Rng(seed);
            Sim = null;
            Task = null;
            job = null;
            fromPrisoner = listWaits = levelsWait = forPeace = forProtection = false;
            unknownFor = 0f;
            // The first note has no other to wait for.
            sinceNote = float.MaxValue;
            screen.Bind();
            for (int room = 0; room < shownTrust.Length; room++) shownTrust[room] = -1;
            RefreshTrust(true);
            levels.Bind(save, list);
            jobs.Bind(save, days);
            foreach (JobScreen one in jobScreens) one.Bind();
            gift.Bind(save);
            gift.Wear(look);
            help.Bind(save);
            loan.Bind(save);
            peace.Bind(save);
            peace.Wear(look);
            outcome.Bind(save);
            if (friend == null) friend = TalkScreen.Beside<FriendScreen>(outcome);
            friend.Bind(save);
            screen.Wear(look);
            screen.ShowMoney(save.Money);
            Hook();
            ShowAsks();
        }

        void Hook()
        {
            screen.EscapeRequested += OpenLevels;
            levels.PlayRequested += AskToPlay;
            levels.EarnRequested += EarnMoney;
            levels.MoneyRequested += BuyMoney;
            jobs.Closed += BackToLevels;
            screen.KitRequested += AskForKit;
            screen.ShopRequested += AskForShop;
            screen.JobsRequested += OpenJobs;
            screen.SeenRead += Continue;
            screen.NoteRead += Told;
            screen.CoverRequested += AskForCover;
            jobs.WorkRequested += Work;
            foreach (JobScreen one in jobScreens)
            {
                one.Finished += Finish;
                one.Again += TryAgain;
                one.Left += Leave;
            }
            gift.Closed += GiftClosed;
            help.Taken += TakeRequest;
            help.Left += LeaveOffer;
            loan.Lent += Lend;
            loan.Refused += Refuse;
            loan.Left += LeaveOffer;
            peace.GiftPressed += GiveGift;
            peace.WorkPressed += WorkForPeace;
            peace.PeaceMade += MakePeace;
            peace.ThrownOut += ThrowOut;
            outcome.Left += LeaveOutcome;
            screen.TalkRequested += AskToTalk;
            friend.FavorPressed += TakeFavor;
            friend.StoryPressed += HearStory;
            friend.TogetherPressed += AskToEscape;
            friend.TogetherAgreed += GoTogether;
            friend.PayPressed += PayProtection;
            friend.WorkPressed += WorkForProtection;
            friend.RefusePressed += RefuseProtection;
            friend.Left += LeaveFriend;
        }

        void Unhook()
        {
            screen.EscapeRequested -= OpenLevels;
            levels.PlayRequested -= AskToPlay;
            levels.EarnRequested -= EarnMoney;
            levels.MoneyRequested -= BuyMoney;
            jobs.Closed -= BackToLevels;
            screen.KitRequested -= AskForKit;
            screen.ShopRequested -= AskForShop;
            screen.JobsRequested -= OpenJobs;
            screen.SeenRead -= Continue;
            screen.NoteRead -= Told;
            screen.CoverRequested -= AskForCover;
            jobs.WorkRequested -= Work;
            foreach (JobScreen one in jobScreens)
            {
                one.Finished -= Finish;
                one.Again -= TryAgain;
                one.Left -= Leave;
            }
            gift.Closed -= GiftClosed;
            help.Taken -= TakeRequest;
            help.Left -= LeaveOffer;
            loan.Lent -= Lend;
            loan.Refused -= Refuse;
            loan.Left -= LeaveOffer;
            peace.GiftPressed -= GiveGift;
            peace.WorkPressed -= WorkForPeace;
            peace.PeaceMade -= MakePeace;
            peace.ThrownOut -= ThrowOut;
            outcome.Left -= LeaveOutcome;
            screen.TalkRequested -= AskToTalk;
            friend.FavorPressed -= TakeFavor;
            friend.StoryPressed -= HearStory;
            friend.TogetherPressed -= AskToEscape;
            friend.TogetherAgreed -= GoTogether;
            friend.PayPressed -= PayProtection;
            friend.WorkPressed -= WorkForProtection;
            friend.RefusePressed -= RefuseProtection;
            friend.Left -= LeaveFriend;
        }

        // Stays on through a rebuild and shows on the player already standing there.
        public void Wear(Look worn)
        {
            look = worn;
            prisonView.Wear(look);
            screen.Wear(look);
            gift.Wear(look);
            peace.Wear(look);
        }

        public void ShowMoney(int amount) => screen.ShowMoney(amount);

        // The first time builds the prison; after that he is back in his own cell with the requests kept.
        public void Open()
        {
            prisonView.gameObject.SetActive(true);
            if (Sim == null)
            {
                ulong prison = seeds.NextULong();
                Sim = new PrisonSim(config.prison, config.stealth, prison, new OfferMaker(save, ThingLevelIds, prison));
                prisonView.Wear(look);
                prisonView.Bind(Sim);
                RefreshTrust(true);
            }
            else Sim.ReturnHome();
            list?.Refresh();
            ShowAsks();
            open = true;
            extraTold = false;
            RefreshGift(0f);
            prisonView.Refresh(Sim, 0f);
            screen.HideSeen();
            screen.HideNote();
            screen.Show();
            ShowHelpers();
            screen.MoveYou(Sim.PlayerPosition);
        }

        // Whatever was open goes with it; a job given up this way leaves its request in place.
        public void Close()
        {
            if (!open) return;
            open = false;
            if (job != null)
            {
                job.Hide();
                job = null;
                if (fromPrisoner) Sim.EndJob(false);
            }
            fromPrisoner = listWaits = levelsWait = forPeace = forProtection = false;
            levels.Hide();
            jobs.Hide();
            if (help.IsOpen || loan.IsOpen)
            {
                help.Hide();
                loan.Hide();
                Sim.EndJob(false);
            }
            if (peace.IsOpen)
            {
                peace.Hide();
                Sim.EndJob(peace.Paid);
            }
            outcome.Hide();
            if (friend.IsOpen) HideFriend();
            if (gift.IsOpen)
            {
                gift.Hide();
                Sim.LeaveBed();
            }
            screen.HideSeen();
            screen.HideNote();
            screen.Hide();
            prisonView.gameObject.SetActive(false);
        }

        public void Tick(Vec2 stick, float dt)
        {
            if (!open) return;
            // A +1 or -1 waits behind the popup and the screens, so it is seen when it floats.
            if (!Blocked && !screen.SeenOpen) screen.StepPops(dt);
            if (Free && (Settle() || Tell(dt))) return;
            // The day can become known or end while the prison is open.
            if (save.SettleProtection() | save.Protected != shownGuard) ShowAsks();
            PrisonState before = Sim.State;
            RefreshGift(dt);
            Sim.Tick(stick, dt);
            prisonView.Refresh(Sim, dt);
            ShowHelpers();
            screen.MoveYou(Sim.PlayerPosition);
            if (before == Sim.State) return;
            if (Sim.State == PrisonState.Seen)
            {
                int letDown = Sim.LetDownRoom;
                int was = letDown > 0 ? save.Trust.Of(letDown) : 0;
                save.Disappoint(letDown);
                screen.ShowSeen(Sim.LostRoom, Sim.ThingRoom, letDown > 0 && save.Trust.Of(letDown) < was ? letDown : -1);
                ShowChange();
            }
            else if (Sim.State == PrisonState.Unwelcome) peace.Open(Sim.JobRoom);
            else if (Sim.State == PrisonState.AtPrisoner) Meet(Sim.JobRoom);
            else if (Sim.State == PrisonState.Bringing) Bring(Sim.JobRoom);
            else if (Sim.State == PrisonState.AtBed) gift.Open();
        }

        public void Relayout()
        {
            screen.Relayout();
            if (levels.IsOpen) levels.Relayout();
            if (jobs.IsOpen) jobs.Relayout();
            if (job != null) job.Refit();
            if (gift.IsOpen) gift.Relayout();
            if (help.IsOpen) help.Relayout();
            if (loan.IsOpen) loan.Relayout();
            if (peace.IsOpen) peace.Relayout();
            if (outcome.IsOpen) outcome.Relayout();
            if (friend.IsOpen) friend.Relayout();
        }

        // The envelope lies on his bed while a gift is ready, and once the day stays unknown past the grace, so the bed can ask for internet.
        void RefreshGift(float dt)
        {
            GiftState state = save.Gift;
            unknownFor = state == GiftState.NoDay ? unknownFor + dt : 0f;
            Sim.GiftWaits = state == GiftState.Ready || state == GiftState.NoDay && unknownFor >= config.prison.giftGraceSeconds;
            prisonView.ShowGift(Sim.GiftWaits);
        }

        void GiftClosed()
        {
            Sim.LeaveBed();
            RefreshGift(0f);
        }

        // A loan that is due is settled on the first free home frame, before the player can move.
        bool Settle()
        {
            LoanEnd? end = save.SettleLoan();
            if (!end.HasValue) return false;
            ShowAsks();
            outcome.ShowEnd(end.Value);
            return true;
        }

        // Who tells the guard now, which friend the player can ask for help and whom he can talk to.
        void ShowHelpers()
        {
            screen.ShowSpeech(prisonView.SpeakingRoom);
            screen.ShowCover(Sim.CoverFrom());
            int beside = Sim.BesideRoom;
            screen.ShowTalk(save.CanTalk(beside) ? beside : -1);
        }

        // The walk goes on under the talk, since he came by himself and nobody asked.
        void AskToTalk()
        {
            int beside = Sim.BesideRoom;
            if (Free && save.CanTalk(beside)) friend.OpenTalk(beside);
        }

        void TakeFavor()
        {
            KitItem? item = save.FavorFrom(friend.Room);
            if (!save.TakeFavor(friend.Room)) return;
            friend.ShowFavor(item.Value);
            ShowAsks();
        }

        void HearStory()
        {
            if (save.HearStory(friend.Room)) friend.ShowStory();
        }

        // The rules are read once, before the first escape with anybody.
        void AskToEscape()
        {
            if (save.Ties.EscapedBefore) GoTogether();
            else friend.ShowRules();
        }

        void GoTogether()
        {
            int room = friend.Room;
            if (!save.EscapesWith(room)) return;
            friend.Hide();
            TogetherRequested?.Invoke(room);
        }

        void LeaveFriend()
        {
            HideFriend();
            ShowChange();
        }

        void PayProtection()
        {
            if (!save.PayProtection()) return;
            friend.ShowProtected();
            ShowAsks();
        }

        void WorkForProtection()
        {
            if (Sim.State != PrisonState.AtPrisoner) return;
            friend.Hide();
            forProtection = true;
            StartJob(save.Economy.relations.peaceJob, true);
        }

        void RefuseProtection()
        {
            save.RefuseProtection();
            friend.Hide();
            Sim.EndJob(true);
            ShowChange();
        }

        // One who asked for something himself keeps his bubble until it is settled.
        void HideFriend()
        {
            friend.Hide();
            if (Sim.State == PrisonState.AtPrisoner) Sim.EndJob(friend.Paid);
        }

        // The friend the button names is the one who helps, since both come from the same state.
        void AskForCover()
        {
            if (Free && Sim.Cover()) ShowHelpers();
        }

        // Each thing the player meets is explained once, on a free frame; a note comes back until it is read.
        bool Tell(float dt)
        {
            sinceNote += dt;
            if (save.Trust.NeedsTelling)
            {
                telling = HomeNote.Trust;
                screen.ShowNote();
                return true;
            }
            if (sinceNote < config.view.prison.noteGapSeconds || !Sim.PlayerSafe) return false;
            int room;
            if (Untold(HomeNote.Snitch) && (room = prisonView.SpeakingRoom) > 0)
                return Say(HomeNote.Snitch, Strings.Get(Strings.Key.SnitchNoteTitle, Roster.Name(room)), Strings.Get(Strings.Key.SnitchNote), Strings.Get(Strings.Key.SnitchNoteEnd));
            if (Untold(HomeNote.Cover) && (room = Sim.CoverFrom()) > 0)
                return Say(HomeNote.Cover, Strings.Get(Strings.Key.CoverNoteTitle, Roster.Name(room)), Strings.Get(Strings.Key.CoverNote, Roster.Name(room)), Strings.Get(Strings.Key.CoverNoteOnce));
            if (Untold(HomeNote.Hearts) && (room = save.HeartsFrom) > 0)
                return Say(HomeNote.Hearts, Strings.Get(Strings.Key.SkillNoteTitle, Roster.Name(room)), Strings.Get(Strings.Key.HeartsNote, save.ExtraHearts), Strings.Get(Strings.Key.SkillNoteEnd));
            if (Untold(HomeNote.Cheaper) && (room = save.DiscountFrom) > 0)
                return Say(HomeNote.Cheaper, Strings.Get(Strings.Key.SkillNoteTitle, Roster.Name(room)), Strings.Get(Strings.Key.CheaperNote, save.PercentOff), Strings.Get(Strings.Key.SkillNoteEnd));
            // The +1 or -1 that a note is about is seen first.
            (int helped, int other) = save.Rivalry;
            if (Untold(HomeNote.Rivals) && other > 0 && !screen.PopShown(other))
                return Say(HomeNote.Rivals, Strings.Get(Strings.Key.RivalsTitle, Roster.Name(other)), Strings.Get(Strings.Key.NoteRivals, Roster.Name(helped), Roster.Name(other)));
            (helped, other) = save.Gossip;
            if (Untold(HomeNote.Gossip) && other > 0 && !screen.PopShown(other))
                return Say(HomeNote.Gossip, Strings.Get(Strings.Key.GossipTitle), Strings.Get(Strings.Key.NoteGossip, Roster.Name(helped), Roster.Name(other)));
            return !extraTold && (TellOfFavor() || TellOfSkill() || TellOfEscaping());
        }

        bool TellOfFavor()
        {
            if (!Untold(HomeNote.Favor)) return false;
            for (int room = 1; room < PrisonMap.Rooms; room++)
            {
                if (!save.HasSomething(room)) continue;
                extraTold = true;
                return Say(HomeNote.Favor, Strings.Get(Strings.Key.FavorTitle, Roster.Name(room)), Strings.Get(Strings.Key.FavorNote, Roster.Name(room)), Strings.Get(Strings.Key.FavorNoteEnd));
            }
            return false;
        }

        bool TellOfSkill()
        {
            foreach (SkillNote skill in SkillNotes)
            {
                int room = Untold(skill.Note) ? save.SkillFrom(skill.Of) : 0;
                if (room == 0) continue;
                extraTold = true;
                return Say(skill.Note, Strings.Get(Strings.Key.SkillNoteTitle, Roster.Name(room)), Strings.Get(skill.Key, skill.Number(save)), Strings.Get(Strings.Key.SkillNoteEnd));
            }
            return false;
        }

        bool TellOfEscaping()
        {
            if (!Untold(HomeNote.Together)) return false;
            for (int room = 1; room < PrisonMap.Rooms; room++)
            {
                if (!save.EscapesWith(room)) continue;
                extraTold = true;
                string name = Roster.Name(room);
                return Say(HomeNote.Together, Strings.Get(Strings.Key.TogetherAsk, name), Strings.Get(Strings.Key.TogetherNote, name), Strings.Get(Strings.Key.FavorNote, name));
            }
            return false;
        }

        bool Untold(HomeNote note) => !save.Trust.Knows(note);

        bool Say(HomeNote note, string title, params string[] words)
        {
            telling = note;
            screen.ShowNote(title, words);
            return true;
        }

        void Told()
        {
            sinceNote = 0f;
            save.Tell(telling);
        }

        void Meet(int room)
        {
            Offer offer = Sim.Letters.Offer(room);
            // The angry one made peace meanwhile, so there is nobody to keep quiet and he has a job instead.
            if (offer.Kind == LetterKind.Protection && !save.NeedsProtection && !Sim.Letters.Ask(room, LetterKind.Job))
            {
                Sim.EndJob(true);
                return;
            }
            if (offer.Kind == LetterKind.Help) help.Open(room, offer, HomeHint.LevelNumber(LevelIds, offer.Level));
            else if (offer.Kind == LetterKind.Loan) loan.Open(room, offer);
            else if (offer.Kind == LetterKind.Protection) friend.OpenProtection(room);
            else StartJob(JobCatalogue.TryGet(offer.Job, out JobDef def) && def.Ready ? offer.Job : JobCatalogue.Laundry, true);
        }

        void Bring(int room)
        {
            string thing = save.Help.Thing;
            int pay = save.GiveThing();
            Sim.EndJob(true);
            ShowAsks();
            RefreshTrust(false);
            outcome.ShowThanks(room, thing, pay);
        }

        // Moves the marks and the faces to what the save says now; a change shows as a +1 or -1 unless it is quiet. It makes strings, so never per frame.
        void RefreshTrust(bool quiet)
        {
            for (int room = 1; room < shownTrust.Length; room++)
            {
                int trust = save.Trust.Of(room);
                if (trust == shownTrust[room]) continue;
                int was = shownTrust[room];
                shownTrust[room] = trust;
                screen.ShowTrust(room, trust);
                screen.ShowSkill(room, save.HasSkill(room));
                prisonView.ShowTrust(room, trust);
                if (!quiet) screen.Pop(room, trust - was);
            }
            screen.ShowRank(save.Economy.relations.RankOf(save.Trust.Done), save.Bonus);
        }

        // The save's trust changed; also for the editor's menu, which changes it from outside.
        public void ShowChange()
        {
            ShowAsks();
            RefreshTrust(false);
        }

        // The hint line and the thing in his bubble follow what was promised; they make strings, so never per frame.
        void ShowAsks()
        {
            shownGuard = save.Protected;
            screen.ShowShield(shownGuard);
            screen.ShowHint(HomeHint.Of(save, LevelIds));
            prisonView.ShowThing(save.Help.Found ? save.Help.Thing : null);
        }

        void TakeRequest()
        {
            if (Sim.State != PrisonState.AtPrisoner) return;
            int room = Sim.JobRoom;
            Offer offer = Sim.Letters.Offer(room);
            if (!save.TakeRequest(room, offer)) return;
            help.Hide();
            Sim.Accept();
            ShowAsks();
        }

        void Lend(int amount)
        {
            if (Sim.State != PrisonState.AtPrisoner) return;
            int room = Sim.JobRoom;
            Offer offer = Sim.Letters.Offer(room);
            if (!save.Lend(room, amount, offer)) return;
            loan.Hide();
            Sim.Accept();
            ShowAsks();
        }

        void Refuse()
        {
            loan.Hide();
            Sim.EndJob(true);
        }

        void LeaveOffer()
        {
            help.Hide();
            loan.Hide();
            Sim.EndJob(false);
        }

        // Paid before anything moves, so closing the game during the scene loses nothing.
        void GiveGift()
        {
            if (Sim.State != PrisonState.Unwelcome || !save.MakePeace(Sim.JobRoom)) return;
            peace.Give();
            ShowChange();
        }

        void MakePeace()
        {
            peace.Hide();
            Sim.EndJob(true);
        }

        void ThrowOut()
        {
            peace.Hide();
            Sim.EndJob(false);
        }

        void WorkForPeace()
        {
            if (Sim.State != PrisonState.Unwelcome) return;
            peace.Hide();
            forPeace = true;
            StartJob(save.Economy.relations.peaceJob, true);
        }

        void StartJob(string id, bool prisoner)
        {
            fromPrisoner = prisoner;
            job = JobScreenOf(id);
            NewTask();
        }

        // The prisoner the job is for, or the player's own cell for one from the list.
        int PayerRoom => fromPrisoner ? Sim.JobRoom : 0;

        void NewTask()
        {
            Task = JobTasks.New(job.Job, config.prison, seeds.NextULong());
            job.Open(Task, forProtection ? 0 : save.JobPay(job.Job, PayerRoom), FreeWords());
        }

        // What the end of a job for nothing says, or null when it pays.
        string FreeWords()
        {
            if (forProtection) return Strings.Get(Strings.Key.JobGuarded, Roster.Name(PayerRoom));
            if (forPeace) return Strings.Get(Strings.Key.JobForgiven, Roster.Name(PayerRoom));
            return PayerRoom > 0 && save.Ties.Owes(PayerRoom) ? Strings.Get(Strings.Key.JobPaidBack, Roster.Name(PayerRoom)) : null;
        }

        // Time ran out: a new one at once, with the letter and the list as they were.
        void TryAgain()
        {
            if (job != null) NewTask();
        }

        IReadOnlyList<string> LevelIds => list != null ? list.Ids : NoLevels;

        IReadOnlyList<string> ThingLevelIds => list != null ? list.ThingIds : NoLevels;

        // Also the way back from a lost level he no longer has the items for.
        public void OpenLevels()
        {
            if (Free && list != null) levels.Open();
        }

        void AskToPlay(int level)
        {
            if (levels.IsOpen && list.CanPlay(level)) LevelRequested?.Invoke(level);
        }

        void EarnMoney()
        {
            if (!levels.IsOpen) return;
            levelsWait = true;
            levels.Hide();
            jobs.Open();
        }

        // The list waits hidden while the game shows the shop, and comes back when it closes.
        void BuyMoney()
        {
            if (!levels.IsOpen) return;
            levelsWait = true;
            levels.Hide();
            MoneyRequested?.Invoke();
        }

        void LeaveOutcome()
        {
            outcome.Hide();
            BackToLevels();
        }

        // A loan that fell due meanwhile comes first, so its money can be spent in the list.
        public void BackToLevels()
        {
            if (!levelsWait || Settle()) return;
            levelsWait = false;
            levels.Open();
        }

        void AskForKit()
        {
            if (CanLeave) KitRequested?.Invoke();
        }

        void AskForShop()
        {
            if (CanLeave) ShopRequested?.Invoke();
        }

        void OpenJobs()
        {
            if (Free) jobs.Open();
        }

        void Work(string id)
        {
            if (!jobs.IsOpen || !JobCatalogue.TryGet(id, out JobDef def) || !def.Ready) return;
            listWaits = true;
            jobs.Hide();
            StartJob(id, false);
        }

        void Continue()
        {
            if (open) Sim.Continue();
        }

        // Paid on the last piece, so closing the game on the button loses nothing.
        void Finish()
        {
            if (forProtection) save.WorkForProtection();
            else job.ShowPaid(save.FinishJob(job.Job, PayerRoom));
            if (fromPrisoner) Sim.EndJob(true);
            ShowAsks();
            RefreshTrust(false);
        }

        void Leave(bool finished)
        {
            bool thrown = forPeace && !finished;
            if (fromPrisoner && !finished && !thrown) Sim.EndJob(false);
            fromPrisoner = forPeace = forProtection = false;
            job = null;
            // Given up, so he is still angry; the walk goes on once the throw is over.
            if (thrown) peace.OpenThrown(Sim.JobRoom);
            if (!listWaits) return;
            listWaits = false;
            jobs.Return();
        }
    }
}
