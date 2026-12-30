using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Hidden.Editor
{
    // Which ad IDs a build may carry follows from its package name alone, so a build with test IDs can never pass for the game.
    public sealed class AdIds
    {
        public const string EnvApp = "HIDDEN_ADMOB_APP_ID";
        public const string EnvMoney = "HIDDEN_ADMOB_REWARDED_MONEY_ID";
        public const string EnvItem = "HIDDEN_ADMOB_REWARDED_ITEM_ID";

        // Google's published samples; they stay in the editor assembly, so no player has them in its code.
        public const string TestPublisher = "ca-app-pub-3940256099942544";
        const string TestApp = TestPublisher + "~3347511713";
        const string TestRewarded = TestPublisher + "/5224354917";

        public string App { get; }
        public string Money { get; }
        public string Item { get; }

        public AdIds(string app, string money, string item)
        {
            App = (app ?? "").Trim();
            Money = (money ?? "").Trim();
            Item = (item ?? "").Trim();
        }

        public static readonly AdIds Test = new AdIds(TestApp, TestRewarded, TestRewarded);

        public static AdIds For(string package, Func<string, string> environment)
        {
            if (package == ReleaseSettings.AdTestApplicationId) return Test;
            return new AdIds(environment(EnvApp), environment(EnvMoney), environment(EnvItem));
        }

        // Names the variable and never the value.
        public List<string> Problems(string package)
        {
            var problems = new List<string>();
            if (package == ReleaseSettings.AdTestApplicationId)
            {
                if (new[] { App, Money, Item }.Any(id => Publisher(id) != TestPublisher)) problems.Add("The ad test build must carry only Google's test IDs.");
                return problems;
            }
            if (package != ReleaseSettings.ApplicationId) problems.Add($"No ad IDs are known for the package {package}.");
            CheckOne(problems, EnvApp, App, '~');
            CheckOne(problems, EnvMoney, Money, '/');
            CheckOne(problems, EnvItem, Item, '/');
            if (problems.Count > 0) return problems;
            if (Publisher(Money) != Publisher(App)) problems.Add($"{EnvMoney} is of another publisher than {EnvApp}.");
            if (Publisher(Item) != Publisher(App)) problems.Add($"{EnvItem} is of another publisher than {EnvApp}.");
            if (Money == Item) problems.Add($"{EnvMoney} and {EnvItem} are the same unit.");
            return problems;
        }

        static void CheckOne(List<string> problems, string name, string id, char separator)
        {
            if (id.Length == 0) problems.Add($"{name} is not set.");
            else if (!Regex.IsMatch(id, "^ca-app-pub-[0-9]{16}" + separator + "[0-9]{10}\\z")) problems.Add($"{name} does not look like an AdMob ID of its kind.");
            else if (Publisher(id) == TestPublisher) problems.Add($"{name} is Google's test ID.");
        }

        static string Publisher(string id) => id.Split('~', '/')[0];
    }
}
