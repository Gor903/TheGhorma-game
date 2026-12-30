using System.Collections.Generic;
using System.Linq;
using Hidden.Editor;
using NUnit.Framework;

namespace Hidden.Tests.Release
{
    public class AdIdsTests
    {
        const string Ours = "ca-app-pub-1111222233334444";
        const string App = Ours + "~1234567890";
        const string Money = Ours + "/1234567891";
        const string Item = Ours + "/1234567892";
        const string Other = "ca-app-pub-9999222233334444";

        static List<string> Problems(string app, string money, string item) => new AdIds(app, money, item).Problems(ReleaseSettings.ApplicationId);

        [Test]
        public void LiveIds_Pass() => CollectionAssert.IsEmpty(Problems(App, " " + Money + "\n", Item));

        [TestCase(null, Money, Item, AdIds.EnvApp)]
        [TestCase(App, "", Item, AdIds.EnvMoney)]
        [TestCase(App, Money, "  ", AdIds.EnvItem)]
        [TestCase(Money, Money, Item, AdIds.EnvApp)]
        [TestCase(App, App, Item, AdIds.EnvMoney)]
        [TestCase(App, Money, Item + "0", AdIds.EnvItem)]
        [TestCase(Other + "~1234567890", Money, Item, AdIds.EnvMoney)]
        [TestCase(App, Other + "/1234567891", Item, AdIds.EnvMoney)]
        [TestCase(App, Money, Other + "/1234567892", AdIds.EnvItem)]
        [TestCase(App, Money, Money, AdIds.EnvItem)]
        [TestCase(AdIds.TestPublisher + "~1234567890", Money, Item, AdIds.EnvApp)]
        [TestCase(App, AdIds.TestPublisher + "/1234567891", Item, AdIds.EnvMoney)]
        [TestCase(App, Money, AdIds.TestPublisher + "/1234567892", AdIds.EnvItem)]
        public void AMissingWrongForeignEqualOrTestId_IsNamed_WithoutItsValue(string app, string money, string item, string name)
        {
            List<string> problems = Problems(app, money, item);
            Assert.IsTrue(problems.Any(p => p.Contains(name)), string.Join(" ", problems));
            Assert.IsFalse(problems.Any(p => p.Contains("ca-app-pub-")), "a value is in the log");
        }

        [Test]
        public void TheGame_NeverGetsTestIds()
        {
            Assert.IsNotEmpty(AdIds.For(ReleaseSettings.ApplicationId, _ => null).Problems(ReleaseSettings.ApplicationId));
            Assert.IsNotEmpty(AdIds.Test.Problems(ReleaseSettings.ApplicationId));
        }

        [Test]
        public void TheAdTest_GetsOnlyTestIds_WhateverTheEnvironmentSays()
        {
            AdIds ids = AdIds.For(ReleaseSettings.AdTestApplicationId, _ => App);
            StringAssert.StartsWith(AdIds.TestPublisher, ids.App);
            CollectionAssert.IsEmpty(ids.Problems(ReleaseSettings.AdTestApplicationId));
            Assert.IsNotEmpty(new AdIds(App, Money, Item).Problems(ReleaseSettings.AdTestApplicationId));
        }

        [Test]
        public void AnotherPackage_IsRefused() => Assert.IsNotEmpty(new AdIds(App, Money, Item).Problems("com.example.other"));
    }
}
