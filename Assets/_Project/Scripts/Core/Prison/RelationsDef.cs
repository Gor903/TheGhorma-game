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
            if (ranks == null)
            {
                problems.Add("relations.ranks is missing");
                return;
            }
            for (int i = 0; i < ranks.Length; i++)
                if (ranks[i].jobs <= (i == 0 ? 0 : ranks[i - 1].jobs) || ranks[i].percent <= (i == 0 ? 0 : ranks[i - 1].percent))
                    problems.Add("relations.ranks must be above 0 and grow");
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
                if (skill.hearts < 0 || skill.percentOff < 0 || skill.hearts + skill.percentOff == 0) problems.Add("relations.skills: '" + skill.id + "' gives nothing");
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

    // What a prisoner who fully trusts the player gives him: more hearts in a level, or cheaper escape items.
    [Serializable]
    public class SkillDef
    {
        public string id;
        public int hearts;
        public int percentOff;
    }
}
