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
            if (ranks == null)
            {
                problems.Add("relations.ranks is missing");
                return;
            }
            for (int i = 0; i < ranks.Length; i++)
                if (ranks[i].jobs <= (i == 0 ? 0 : ranks[i - 1].jobs) || ranks[i].percent <= (i == 0 ? 0 : ranks[i - 1].percent))
                    problems.Add("relations.ranks must be above 0 and grow");
        }
    }

    [Serializable]
    public class RankDef
    {
        public int jobs;
        public int percent;
    }
}
