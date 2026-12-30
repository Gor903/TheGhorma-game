using System.Collections.Generic;

namespace Hidden.Core
{
    // The line under the prison: what he promised, who owes him, who keeps the others quiet, who is angry, whom he owes a job, or how the prison works when there is none of it.
    public static class HomeHint
    {
        public static string Of(PlayerSave save, IReadOnlyList<string> levels)
        {
            string help = Help(save.Help, levels);
            string loan = Loan(save.Loan);
            if (help != null && loan != null) return help + "\n" + loan;
            return help ?? loan ?? Guarded(save) ?? Angry(save.Trust) ?? Owed(save.Ties) ?? Strings.Get(Strings.Key.PrisonHint);
        }

        static string Guarded(PlayerSave save) => save.Protected ? Strings.Get(Strings.Key.ProtectionHint, Roster.Name(save.ProtectorRoom)) : null;

        static string Owed(TiesRecord ties)
        {
            for (int room = 1; room < PrisonMap.Rooms; room++)
                if (ties.Owes(room)) return Strings.Get(Strings.Key.FavorOwed, Roster.Name(room));
            return null;
        }

        static string Angry(TrustRecord trust)
        {
            for (int room = 1; room < PrisonMap.Rooms; room++)
                if (trust.Angry(room)) return Strings.Get(Strings.Key.HintAngry, Roster.Name(room));
            return null;
        }

        // The number a player knows the level by, from 1.
        public static int LevelNumber(IReadOnlyList<string> levels, string level)
        {
            for (int i = 0; i < levels.Count; i++)
                if (levels[i] == level) return i + 1;
            return 0;
        }

        static string Help(HelpRecord help, IReadOnlyList<string> levels)
        {
            if (!help.Active) return null;
            string who = Roster.Name(help.Room);
            string thing = ThingCatalogue.Name(help.Thing);
            return help.Found ? Strings.Get(Strings.Key.HintBring, who, thing) : Strings.Get(Strings.Key.HintFind, who, thing, LevelNumber(levels, help.Level));
        }

        static string Loan(LoanRecord loan)
        {
            if (!loan.Active || loan.Due) return null;
            string who = Roster.Name(loan.Room);
            string back = MoneyText.Of(loan.Back);
            return loan.Left == 1 ? Strings.Get(Strings.Key.HintLoanLast, who, back) : Strings.Get(Strings.Key.HintLoan, who, back, loan.Left);
        }
    }
}
