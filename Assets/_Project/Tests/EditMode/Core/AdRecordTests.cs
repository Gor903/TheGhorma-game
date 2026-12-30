using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    public class AdRecordTests
    {
        [Test]
        public void ANewDay_StartsAgain()
        {
            var record = new AdRecord();
            record.Add(5);
            record.Add(5);
            Assert.AreEqual(2, record.Watched(5));
            Assert.AreEqual(0, record.Watched(6), "a later day has none yet");
            Assert.AreEqual("day:5,watched:2", record.Save());

            record.Add(6);
            Assert.AreEqual(1, record.Watched(6));
            Assert.AreEqual("day:6,watched:1", record.Save());
        }

        [Test]
        public void AnUnknownOrEarlierDay_ForgetsNothing()
        {
            AdRecord record = AdRecord.Load("day:12,watched:3");
            Assert.AreEqual(3, record.Watched(null));
            Assert.AreEqual(3, record.Watched(11));
            Assert.AreEqual(3, record.Watched(12));

            record.Add(null);
            record.Add(11);
            Assert.AreEqual("day:12,watched:5", record.Save());
        }

        [TestCase(null, "")]
        [TestCase("", "")]
        [TestCase("day", "")]
        [TestCase("day:-1,watched:x,:3,DAY:2", "")]
        [TestCase("day:5:6,watched:1", "watched:1")]
        [TestCase("day:3,day:7,watched:2,watched:5,watched:4", "day:7,watched:5")]
        [TestCase("day:9,watched:99999", "day:9,watched:9999")]
        [TestCase("day:99999999999,watched:4", "watched:4")]
        public void Damage_NeverThrows_AndKeepsTheHigher(string text, string saved)
        {
            Assert.AreEqual(saved, AdRecord.Load(text).Save());
        }

        [Test]
        public void AHostileText_StaysSmall()
        {
            AdRecord record = AdRecord.Load(new string('x', 100000) + ",watched:7");
            Assert.AreEqual("", record.Save());
            Assert.AreEqual(0, record.Watched(1));
        }

        [Test]
        public void TheCount_StopsAtItsLimit()
        {
            var record = AdRecord.Load("day:1,watched:9999");
            record.Add(1);
            Assert.AreEqual("day:1,watched:9999", record.Save());
        }
    }
}
