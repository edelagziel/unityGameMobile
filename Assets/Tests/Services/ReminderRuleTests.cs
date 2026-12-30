using System;
using System.Globalization;
using Game.Services.Notifications;
using NUnit.Framework;

namespace Game.Services.Tests
{
    /// <summary>Our reminder rule: 24 hours after leaving, only between 09:00 and 22:00.</summary>
    public sealed class ReminderRuleTests
    {
        [TestCase("2026-12-27 18:30", "2026-12-28 18:30")] // the same hour tomorrow
        [TestCase("2026-12-27 09:00", "2026-12-28 09:00")]
        [TestCase("2026-12-27 21:59", "2026-12-28 21:59")]
        [TestCase("2026-12-27 22:00", "2026-12-29 09:00")] // too late: the next morning
        [TestCase("2026-12-27 23:30", "2026-12-29 09:00")]
        [TestCase("2026-12-28 00:10", "2026-12-29 09:00")] // night: the same morning
        [TestCase("2026-12-28 08:59", "2026-12-29 09:00")]
        public void TheReminderComesADayLaterAndNeverAtNight(string leftAt, string expected) =>
            Assert.AreEqual(At(expected), ReminderRule.FireTime(At(leftAt)));

        [Test]
        public void TheTextNamesTheRealReward() =>
            Assert.AreEqual("200 Cash is waiting", ReminderRule.Title(200));

        private static DateTime At(string time) => DateTime.Parse(time, CultureInfo.InvariantCulture);
    }
}
