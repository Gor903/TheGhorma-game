using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // The one owner of the save: clothes, money, won levels, job counts, the daily gift, the request taken on, the loan, the paid purchases and the prisoners' trust share a single text, so only one object may read and write it.
    public sealed class PlayerSave
    {
        const string GiftSource = "daily_gift";
        const string AdSource = "ad";
        const string HelpSource = "help";
        const string LoanSource = "loan";
        const int NoRoom = 0;

        readonly IWardrobeStore store;
        readonly Wallet wallet;
        readonly LevelRecord levels;
        readonly JobRecord jobs;
        readonly GiftRecord gift;
        readonly PaidRecord paid;
        readonly AdRecord ads;
        readonly IDaySource days;
        // He heard a no and waits for the next win before he asks again; not saved.
        bool refused;

        public Wardrobe Wardrobe { get; }
        public EconomyDef Economy { get; }
        public HelpRecord Help { get; }
        public LoanRecord Loan { get; }
        public TrustRecord Trust { get; private set; }
        public TiesRecord Ties { get; private set; }
        // Whom the player helped last and who minded it, for the home to tell; not saved.
        public (int Room, int Other) Rivalry { get; private set; }
        // And who heard of it from his friend.
        public (int Room, int Other) Gossip { get; private set; }
        public int Money => wallet.Money;

        // Money or items changed.
        public event Action Changed;
        // Who paid and how much really arrived, once it is saved.
        public event Action<string, int> Earned;

        public PlayerSave(IWardrobeStore store, EconomyDef economy, IDaySource days = null)
        {
            this.store = store;
            this.days = days ?? new UnknownDay();
            Economy = economy;
            Wardrobe = Wardrobe.Load(store.Load());
            wallet = Wallet.Load(Wardrobe.Money, economy);
            levels = LevelRecord.Load(Wardrobe.Levels);
            jobs = JobRecord.Load(Wardrobe.Jobs);
            gift = GiftRecord.Load(Wardrobe.Gift);
            paid = PaidRecord.Load(Wardrobe.Paid);
            Trust = TrustRecord.Load(Wardrobe.Trust, economy.relations);
            Ties = TiesRecord.Load(Wardrobe.Ties);
            wallet.PercentOff = () => PercentOff;
            // His good name never falls, so no request was ever taken on at a higher bonus than today's.
            Help = HelpRecord.Load(Wardrobe.Help, RelationsDef.Raise(economy.help.max, Bonus));
            ads = AdRecord.Load(Wardrobe.Ads);
            Loan = LoanRecord.Load(Wardrobe.Loan, Wardrobe.Liars, economy.loan);
        }

        public int Owned(KitItem item) => wallet.Owned(item);

        public bool Takes(KitItem item) => wallet.Takes(item);

        public bool HasRoom => wallet.HasRoom;

        // What an item costs him today, with a friend's help.
        public int Price(KitItem item) => wallet.Price(item);

        public bool CanBuy(KitItem item) => wallet.CanBuy(item);

        // The money leaves and the item arrives in the same write.
        public bool Buy(KitItem item) => Saved(wallet.Buy(item));

        public bool HasAll(IReadOnlyList<NeedDef> needs)
        {
            for (int i = 0; needs != null && i < needs.Count; i++)
                if (wallet.Missing(needs[i]) > 0) return false;
            return true;
        }

        public int MissingPrice(IReadOnlyList<NeedDef> needs) => wallet.MissingPrice(needs);

        // Everything a level still lacks, in one write; the items picked for other levels stay as they are.
        public bool BuyMissing(IReadOnlyList<NeedDef> needs) => Saved(wallet.BuyMissing(needs));

        public bool Use(KitItem item) => Saved(wallet.Use(item));

        // Any payer may call it: a job, a side task, a purchase; the source only names who paid.
        public bool Earn(string source, int amount)
        {
            int before = Money;
            if (!Saved(wallet.Add(amount))) return false;
            Earned?.Invoke(source, Money - before);
            return true;
        }

        // Asked before a pack is bought, so real money never buys what he cannot hold.
        public bool Fits(int amount) => (long)Money + amount <= Economy.maxMoney;

        // The money and the mark go in one write; false when this purchase was paid before. It always writes, since an earlier write may have failed.
        public bool PayPack(PackDef pack, string token)
        {
            bool isNew = paid.Add(pack.id, token);
            if (isNew) wallet.AddBought(pack.money);
            Saved(true);
            if (isNew) Earned?.Invoke(pack.id, pack.money);
            return isNew;
        }

        public bool HasWon(string level) => levels.Won(level);

        // For the editor's menu: a win that pays nothing and counts for no loan.
        public void MarkWon(IReadOnlyList<string> ids)
        {
            foreach (string id in ids) levels.Win(id);
            Saved(true);
        }

        public bool WasPaid(string level, string reward) => levels.Paid(level, reward);

        // The money, the marks, the found thing and the loan's count go in one write, so closing the game neither loses a reward nor pays it twice; the level is the source.
        public void Win(string level, int amount, IReadOnlyList<string> onceOnly, bool thingFound = false)
        {
            Loan.CountDown();
            if (thingFound) Help.Find();
            Ties.UseWay();
            refused = false;
            // Without a day to end it, protection would last for ever.
            if (!days.Today.HasValue) Ties.EndGuard();
            levels.Win(level);
            foreach (string reward in onceOnly) levels.Pay(level, reward);
            if (Earn(level, amount)) return;
            Write();
        }

        // What finishing the job would pay now; halves round up.
        public int JobPay(string job)
        {
            int pay = RelationsDef.Raise(Economy.JobPay(job), JobPercent);
            if (jobs.Done(job, days.Today) < Economy.jobsAtFullPayPerDay) return pay;
            return (int)Math.Round((double)pay * Economy.laterJobShare, MidpointRounding.AwayFromZero);
        }

        // What everybody adds to a prisoner's pay for the player's good name, in percent.
        public int Bonus => Economy.relations.PercentOf(Trust.Done);

        // The same job done for a prisoner: a good name raises it, and an angry one or one who is owed a job gets it for nothing.
        public int JobPay(string job, int room)
        {
            if (room == NoRoom) return JobPay(job);
            return Trust.Angry(room) || Ties.Owes(room) ? 0 : RelationsDef.Raise(JobPay(job), Bonus);
        }

        // The money, the count, the loan's count and the trust go in one write, so closing the game neither loses a pay nor gives a full one twice; returns the pay.
        public int FinishJob(string job, int room = NoRoom)
        {
            int pay = JobPay(job, room);
            // A job for nothing uses up none of the day's full pays.
            if (pay > 0) jobs.Finish(job, days.Today);
            Loan.CountDown();
            if (room != NoRoom)
            {
                Ties.Owe(room, false);
                Please(room);
            }
            if (!Earn(job, pay)) Write();
            return pay;
        }

        public GiftState Gift => gift.StateOn(days.Today);

        // Which of the seven gifts the state is about, from 0.
        public int GiftIndex => gift.IndexOn(days.Today);

        // What that one of the seven gifts gives this player.
        public int GiftPay(int index) => Economy.dailyGift[index] + GiftMore;

        // The money and the day go in one write, so closing the game neither loses a gift nor gives it twice; false when none is ready.
        public bool TakeGift()
        {
            int? today = days.Today;
            int index = gift.IndexOn(today);
            if (!today.HasValue || !gift.Take(today.Value)) return false;
            if (!Earn(GiftSource, GiftPay(index))) Write();
            return true;
        }

        // How many ads can still pay today, or null while the day is unknown, when like the daily gift none can.
        public int? AdsLeft
        {
            get
            {
                int? today = days.Today;
                return today.HasValue ? Math.Max(0, Economy.ads.perDay - ads.Watched(today)) : (int?)null;
            }
        }

        // For an ad already watched, so it asks nothing; the money and the count go in one write, and it returns what really arrived.
        public int PayAd()
        {
            int before = Money;
            ads.Add(days.Today);
            if (!Earn(AdSource, Economy.ads.pay))
            {
                // A full wallet pays nothing, but the ad still counts and the shop shows it.
                Write();
                Changed?.Invoke();
            }
            return Money - before;
        }

        // The item is owned and on in one write; false when he had it or it is not got with an ad.
        public bool GiveAdItem(ItemDef item)
        {
            if (!item.ByAd || !Wardrobe.Grant(item.Id)) return false;
            Wardrobe.Wear(item.Id);
            Write();
            return true;
        }

        // At the start of the game: a request from a build with other levels stays possible.
        public void KeepHelpIn(IReadOnlyList<string> levels) => Help.KeepIn(levels);

        // False while another request is under way.
        public bool TakeRequest(int room, Offer offer)
        {
            if (offer.Kind != LetterKind.Help || Help.Active) return false;
            Help.Start(room, offer);
            return Saved(true);
        }

        // The pay arrives and the request goes in one write; returns the pay, or 0 with nothing to give.
        public int GiveThing()
        {
            if (!Help.Found) return 0;
            int pay = Help.Pay;
            Please(Help.Room);
            Help.End();
            if (!Earn(HelpSource, pay)) Write();
            return pay;
        }

        // Hearts on top of a level's own, from friends who know how.
        public int ExtraHearts => Skill(s => s.hearts);

        // Whether this prisoner gives the player what he is good at.
        public bool HasSkill(int room)
        {
            RelationsDef relations = Economy.relations;
            if (Trust.Of(room) < relations.skillTrust) return false;
            foreach (SkillDef skill in relations.skills)
                if (skill.id == Roster.Ids[room]) return true;
            return false;
        }

        // Who gives more hearts or a lower price now, or no room.
        public int HeartsFrom => SkillFrom(s => s.hearts);
        public int DiscountFrom => SkillFrom(s => s.percentOff);
        public int PercentOff => Skill(s => s.percentOff);

        // Who gives something of this kind now, or no room.
        public int SkillFrom(Func<SkillDef, int> of)
        {
            foreach (SkillDef skill in Economy.relations.skills)
                if (of(skill) > 0 && Roster.TryRoom(skill.id, out int room) && HasSkill(room)) return room;
            return NoRoom;
        }

        // For the editor's menu.
        public void ForgetRelations()
        {
            Trust = TrustRecord.Load("", Economy.relations);
            Ties = TiesRecord.Load("");
            refused = false;
            Rivalry = Gossip = default;
            Write();
        }

        // For the editor's menu; the game itself raises trust one job at a time.
        public void Befriend(int room, int trust)
        {
            while (Trust.Of(room) < Math.Min(trust, TrustRecord.Most)) Trust.Raise(room);
            Write();
        }

        int Skill(Func<SkillDef, int> of)
        {
            int sum = 0;
            foreach (SkillDef skill in Economy.relations.skills)
                if (Roster.TryRoom(skill.id, out int room) && HasSkill(room)) sum += of(skill);
            return sum;
        }

        void Please(int room)
        {
            RelationsDef relations = Economy.relations;
            Trust.Raise(room);
            Trust.Finish(DoneTimes);
            // His enemy minds, but never so much that helping gets the player thrown out.
            int rival = relations.RivalOf(room);
            if (rival != NoRoom && Trust.Of(rival) > 1)
            {
                Trust.Lower(rival);
                Rivalry = (room, rival);
            }
            int friend = relations.FriendOf(room);
            // Praise opens no door: with an angry one the player must make peace himself.
            if (friend == NoRoom || Trust.Angry(friend) || Trust.Of(room) < relations.gossipTrust || Trust.Of(friend) >= relations.gossipMost) return;
            Trust.Raise(friend);
            Gossip = (room, friend);
        }

        // The guard caught the player on an errand for him.
        public void Disappoint(int room)
        {
            if (room <= NoRoom) return;
            Trust.Lower(room);
            // His friend hears of it, but only the one who was let down can get angry.
            int friend = Economy.relations.FriendOf(room);
            if (friend != NoRoom && Trust.Of(friend) > 1)
            {
                Trust.Lower(friend);
                Gossip = (room, friend);
            }
            Write();
        }

        // The item he would give for nothing, or null for one who gives none or none now.
        public KitItem? FavorFrom(int room)
        {
            FavorDef favor = Economy.relations.favor;
            if (room <= NoRoom || Trust.Of(room) < favor.trust || Ties.Owes(room)) return null;
            foreach (GiverDef gift in favor.gifts)
                if (gift.id == Roster.Ids[room] && KitCatalogue.TryGet(gift.item, out KitItemDef def)) return wallet.Owned(def.Item) < Economy.maxOwned ? def.Item : (KitItem?)null;
            return null;
        }

        // The item arrives and the job is owed in one write.
        public bool TakeFavor(int room)
        {
            KitItem? item = FavorFrom(room);
            if (!item.HasValue) return false;
            wallet.Give(item.Value);
            Ties.Owe(room, true);
            return Saved(true);
        }

        public bool HasStory(int room) => room > NoRoom && Trust.Of(room) >= Economy.relations.storyTrust && !Ties.KnowsStory(room);

        // His story comes with the way out of a level, shown until that level is won.
        public bool HearStory(int room)
        {
            if (!HasStory(room)) return false;
            Ties.Tell(room);
            Write();
            return true;
        }

        // Whether there is anything to talk about with him; asked every frame, so it makes nothing.
        public bool CanTalk(int room) => HasSomething(room) || EscapesWith(room);

        // A thing or a story that is still his to give.
        public bool HasSomething(int room) => FavorFrom(room).HasValue || HasStory(room);

        public int ProtectorRoom => Roster.TryRoom(Economy.relations.protection.id, out int room) ? room : NoRoom;

        // Nobody tells the guard until the day is over; while the day is unknown it cannot be over.
        public bool Protected
        {
            get
            {
                int? until = Ties.GuardDay;
                return until.HasValue && (!days.Today.HasValue || until == days.Today);
            }
        }

        // The day it was bought on is unknown, so a win ends it.
        public bool ProtectedUntilWin => Ties.GuardDay == 0;

        // He offers it only while somebody else could tell on the player.
        public bool NeedsProtection
        {
            get
            {
                int protector = ProtectorRoom;
                if (refused || Protected || Trust.Angry(protector)) return false;
                for (int room = 1; room < PrisonMap.Rooms; room++)
                    if (room != protector && Trust.Angry(room)) return true;
                return false;
            }
        }

        // Protection bought before the day was known lasts through that day, and an old one is forgotten; true when something changed.
        public bool SettleProtection()
        {
            int? until = Ties.GuardDay;
            int? today = days.Today;
            if (!until.HasValue || !today.HasValue || until == today) return false;
            if (until == 0) Ties.Guard(today);
            else Ties.EndGuard();
            Write();
            return true;
        }

        public bool CanPayProtection => NeedsProtection && Money >= Economy.relations.protection.price;

        public bool PayProtection()
        {
            if (!NeedsProtection || !wallet.Spend(Economy.relations.protection.price)) return false;
            Ties.Guard(days.Today);
            return Saved(true);
        }

        // The other way to pay: a job for nothing, in the same write as what it brings; it is also the free job a favor of his costs.
        public void WorkForProtection()
        {
            Ties.Guard(days.Today);
            Loan.CountDown();
            Ties.Owe(ProtectorRoom, false);
            Please(ProtectorRoom);
            Write();
        }

        // He takes a no badly, but not so badly that he throws the player out.
        public bool MindsANo => Trust.Of(ProtectorRoom) > 1;

        public void RefuseProtection()
        {
            int protector = ProtectorRoom;
            refused = true;
            if (MindsANo) Trust.Lower(protector);
            Write();
        }

        // Whether he trusts the player enough to go with him.
        public bool EscapesWith(int room) => room > NoRoom && Trust.Of(room) >= Economy.relations.together.trust;

        // Heavy doors in a level stand open for him.
        public bool OpensDoors => Skill(s => s.doors) > 0;

        public int GiftMore => Skill(s => s.giftMore);
        public int JobPercent => Skill(s => s.jobPercent);
        public int StealPercent => Skill(s => s.stealPercent);
        public int EnvelopePercent => Skill(s => s.envelopePercent);
        // How often a finished job counts for his good name.
        public int DoneTimes => 1 + Skill(s => s.doneMore);
        // How often each friend makes a noise before the next level.
        public int Noises => 1 + Skill(s => s.noises);

        // What trust is was explained, which happens once.
        public void TellOfTrust() => Tell(HomeNote.Trust);

        // Each note is read once.
        public void Tell(HomeNote note)
        {
            if (Trust.Knows(note)) return;
            Trust.Tell(note);
            Write();
        }

        public bool CanMakePeace(int room) => Trust.Angry(room) && Money >= Economy.relations.peacePrice;

        // A small gift opens an angry prisoner's door again; the money and the trust go in one write.
        public bool MakePeace(int room)
        {
            if (!CanMakePeace(room) || !wallet.Spend(Economy.relations.peacePrice)) return false;
            Trust.Raise(room);
            return Saved(true);
        }

        // What he promises for that much.
        public int BackFor(int room, int amount) => LoanDef.Back(amount, Economy.loan.Of(Roster.Ids[room]).percent);

        // The money leaves and the loan is noted in one write; false while one is out, or when the amount is not on offer or not there.
        public bool Lend(int room, int amount, Offer offer)
        {
            if (offer.Kind != LetterKind.Loan || Loan.Active || !Economy.loan.Offers(amount) || !wallet.Spend(amount)) return false;
            Loan.Start(room, amount, BackFor(room, amount), Economy.loan.finishes, offer.WillPay);
            return Saved(true);
        }

        // Pays a loan that is due, or remembers the lie, and removes it in one write; null when none is due.
        public LoanEnd? SettleLoan()
        {
            if (!Loan.Due) return null;
            LoanEnd end = Loan.End();
            if (!end.Paid || !Earn(LoanSource, end.Amount)) Write();
            return end;
        }

        public bool Take(KitItem item) => Saved(wallet.Take(item));

        public bool Leave(KitItem item) => Saved(wallet.Leave(item));

        public void Write()
        {
            Wardrobe.Money = wallet.Save();
            Wardrobe.Levels = levels.Save();
            Wardrobe.Jobs = jobs.Save();
            Wardrobe.Gift = gift.Save();
            Wardrobe.Help = Help.Save();
            Wardrobe.Loan = Loan.Save();
            Wardrobe.Liars = Loan.SaveLiars();
            Wardrobe.Paid = paid.Save();
            Wardrobe.Trust = Trust.Save();
            Wardrobe.Ties = Ties.Save();
            Wardrobe.Ads = ads.Save();
            store.Save(Wardrobe.Save());
        }

        bool Saved(bool changed)
        {
            if (!changed) return false;
            Write();
            Changed?.Invoke();
            return true;
        }
    }
}
