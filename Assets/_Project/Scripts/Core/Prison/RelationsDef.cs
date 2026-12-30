using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // How prisoners feel about the player: where trust starts, what peace costs, and what a good name pays.
    [Serializable]
    public class RelationsDef
    {
        public int startTrust;
        public int peacePrice;
        // The job a prisoner may be worked off for nothing after he threw the player out.
        public string peaceJob;
        // The steps above a new player, lowest first.
        public RankDef[] ranks;
        public SnitchDef snitch;
        public CoverDef cover;
        // From this trust on a prisoner shares what he is good at.
        public int skillTrust;
        public SkillDef[] skills;
        // Pairs who hate each other, and pairs who talk about the player; a prisoner is in at most one pair of each.
        public PairDef[] rivals;
        public PairDef[] friends;
        // From this trust on a helped prisoner praises the player to his friend, which lifts the friend no higher than gossipMost.
        public int gossipTrust;
        public int gossipMost;
        // How much of a borrower's lying full trust takes away.
        public float honestShare;
        public FavorDef favor;
        public ProtectionDef protection;
        // From this trust on he tells his story.
        public int storyTrust;
        public TogetherDef together;

        // Whom he hates, or 0.
        public int RivalOf(int room) => Other(rivals, room);

        // Who hears what the player did for him, or 0.
        public int FriendOf(int room) => Other(friends, room);

        static int Other(PairDef[] pairs, int room)
        {
            foreach (PairDef pair in pairs)
            {
                string other = pair.a == Roster.Ids[room] ? pair.b : pair.b == Roster.Ids[room] ? pair.a : null;
                if (other != null && Roster.TryRoom(other, out int found)) return found;
            }
            return 0;
        }

        // How often a borrower pays at this trust: his own share up to where trust starts, and more from there.
        public float PaysShare(float share, int trust)
        {
            float above = Math.Max(0, trust - startTrust) / (float)(TrustRecord.Most - startTrust);
            return share + (1f - share) * honestShare * above;
        }

        // How many steps so many finished jobs have earned, from 0.
        public int RankOf(int done)
        {
            int rank = 0;
            while (rank < ranks.Length && done >= ranks[rank].jobs) rank++;
            return rank;
        }

        public int PercentOf(int done)
        {
            int rank = RankOf(done);
            return rank == 0 ? 0 : ranks[rank - 1].percent;
        }

        // Halves round up, for the player.
        public static int Raise(int pay, int percent) => (int)Math.Round(pay * (100.0 + percent) / 100.0, MidpointRounding.AwayFromZero);

        internal void Validate(List<string> problems)
        {
            // A new player nobody lets in could never begin.
            if (startTrust < 1 || startTrust > TrustRecord.Most) problems.Add("relations.startTrust must be 1 to " + TrustRecord.Most);
            if (peacePrice < 1) problems.Add("relations.peacePrice must be above 0");
            if (peaceJob == null || !JobCatalogue.TryGet(peaceJob, out JobDef job) || !job.Ready) problems.Add("relations.peaceJob must be a ready job");
            if (snitch == null) problems.Add("relations.snitch is missing");
            else if (!(snitch.firstSeconds > 0f && snitch.everySeconds > 0f && snitch.holdSeconds > 0f)) problems.Add("relations.snitch: every time must be above 0");
            if (cover == null) problems.Add("relations.cover is missing");
            else
            {
                if (cover.trust <= startTrust || cover.trust > TrustRecord.Most) problems.Add("relations.cover.trust must be above startTrust and at most " + TrustRecord.Most);
                if (!(cover.holdSeconds > 0f)) problems.Add("relations.cover.holdSeconds must be above 0");
            }
            ValidateSkills(problems);
            ValidateTies(problems);
            if (ranks == null)
            {
                problems.Add("relations.ranks is missing");
                return;
            }
            for (int i = 0; i < ranks.Length; i++)
                if (ranks[i].jobs <= (i == 0 ? 0 : ranks[i - 1].jobs) || ranks[i].percent <= (i == 0 ? 0 : ranks[i - 1].percent))
                    problems.Add("relations.ranks must be above 0 and grow");
        }

        void ValidateTies(List<string> problems)
        {
            ValidatePairs("relations.rivals", rivals, problems);
            ValidatePairs("relations.friends", friends, problems);
            if (gossipTrust < 1 || gossipTrust > TrustRecord.Most) problems.Add("relations.gossipTrust must be 1 to " + TrustRecord.Most);
            if (gossipMost < 1 || gossipMost > TrustRecord.Most) problems.Add("relations.gossipMost must be 1 to " + TrustRecord.Most);
            if (!(honestShare >= 0f && honestShare <= 1f)) problems.Add("relations.honestShare must be from 0 to 1");
            if (storyTrust <= startTrust || storyTrust > TrustRecord.Most) problems.Add("relations.storyTrust must be above startTrust and at most " + TrustRecord.Most);
            if (favor == null || favor.gifts == null) problems.Add("relations.favor is missing");
            else
            {
                if (favor.trust <= startTrust || favor.trust > TrustRecord.Most) problems.Add("relations.favor.trust must be above startTrust and at most " + TrustRecord.Most);
                var ids = new HashSet<string>();
                foreach (GiverDef gift in favor.gifts)
                {
                    if (!Roster.TryRoom(gift.id, out _) || !ids.Add(gift.id)) problems.Add("relations.favor: '" + gift.id + "' is unknown or listed twice");
                    if (!KitCatalogue.TryGet(gift.item, out _)) problems.Add("relations.favor: unknown item '" + gift.item + "'");
                }
            }
            if (together == null) problems.Add("relations.together is missing");
            else
            {
                if (together.trust <= startTrust || together.trust > TrustRecord.Most) problems.Add("relations.together.trust must be above startTrust and at most " + TrustRecord.Most);
                if (together.pay < 1) problems.Add("relations.together.pay must be above 0");
            }
            if (protection == null) problems.Add("relations.protection is missing");
            else
            {
                if (!Roster.TryRoom(protection.id, out _)) problems.Add("relations.protection: unknown prisoner '" + protection.id + "'");
                if (protection.price < 1) problems.Add("relations.protection.price must be above 0");
            }
        }

        static void ValidatePairs(string name, PairDef[] pairs, List<string> problems)
        {
            if (pairs == null)
            {
                problems.Add(name + " is missing");
                return;
            }
            var ids = new HashSet<string>();
            foreach (PairDef pair in pairs)
                foreach (string id in new[] { pair.a, pair.b })
                    if (!Roster.TryRoom(id, out _) || !ids.Add(id)) problems.Add(name + ": '" + id + "' is unknown or listed twice");
        }

        void ValidateSkills(List<string> problems)
        {
            if (skillTrust <= startTrust || skillTrust > TrustRecord.Most) problems.Add("relations.skillTrust must be above startTrust and at most " + TrustRecord.Most);
            if (skills == null)
            {
                problems.Add("relations.skills is missing");
                return;
            }
            var ids = new HashSet<string>();
            int off = 0;
            foreach (SkillDef skill in skills)
            {
                if (!Roster.TryRoom(skill.id, out _)) problems.Add("relations.skills: unknown prisoner '" + skill.id + "'");
                if (!ids.Add(skill.id)) problems.Add("relations.skills: '" + skill.id + "' is listed twice");
                if (skill.Least < 0 || skill.Sum == 0) problems.Add("relations.skills: '" + skill.id + "' gives nothing");
                off += Math.Max(0, skill.percentOff);
            }
            // Free items would make money pointless.
            if (off >= 100) problems.Add("relations.skills: percentOff adds up to 100 or more");
        }
    }

    [Serializable]
    public class RankDef
    {
        public int jobs;
        public int percent;
    }

    // An angry prisoner calls the guard to the player's cell: how soon after he comes home, how often after that, and how long the guard stands there.
    [Serializable]
    public class SnitchDef
    {
        public float firstSeconds;
        public float everySeconds;
        public float holdSeconds;
    }

    // A friend makes a noise and the guard goes to look: from which trust, and for how long he stands there.
    [Serializable]
    public class CoverDef
    {
        public int trust;
        public float holdSeconds;
    }

    // The level for two: from which trust a friend comes along, and what the first escape with each one pays.
    [Serializable]
    public class TogetherDef
    {
        public int trust;
        public int pay;
    }

    [Serializable]
    public class PairDef
    {
        public string a;
        public string b;
    }

    // A friend's one free item, for which the player then owes him a job: from which trust, and who gives what.
    [Serializable]
    public class FavorDef
    {
        public int trust;
        public GiverDef[] gifts;
    }

    [Serializable]
    public class GiverDef
    {
        public string id;
        public string item;
    }

    // Who keeps the snitches quiet for a day, and what he asks for it; one free job is always the other way.
    [Serializable]
    public class ProtectionDef
    {
        public string id;
        public int price;
    }

    // What a prisoner who fully trusts the player gives him; each has one kind, the rest stay zero.
    [Serializable]
    public class SkillDef
    {
        public string id;
        public int hearts;
        public int percentOff;
        // More in every guard's pocket, more in the envelope, more for every job, each in percent.
        public int stealPercent;
        public int envelopePercent;
        public int jobPercent;
        // Game money on top of every daily gift.
        public int giftMore;
        // Times more that each friend makes a noise.
        public int noises;
        // How much more a finished job counts for the good name.
        public int doneMore;
        // 1 for the one who pushes heavy doors open.
        public int doors;

        internal int Sum => hearts + percentOff + stealPercent + envelopePercent + jobPercent + giftMore + noises + doneMore + doors;
        internal int Least => Math.Min(Math.Min(Math.Min(hearts, percentOff), Math.Min(stealPercent, envelopePercent)), Math.Min(Math.Min(jobPercent, giftMore), Math.Min(Math.Min(noises, doors), doneMore)));
    }
}
