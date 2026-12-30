using System;

namespace Game.Services.Notifications
{
    /// <summary>
    /// Our reminder rule (DECISIONS.md, 2026-12-27): one reminder, 24 hours after the player leaves,
    /// never at night, with a text that is true.
    /// </summary>
    public static class ReminderRule
    {
        public const int HoursAfterLeaving = 24;
        public const int FirstHour = 9;  // not before 09:00
        public const int LastHour = 22;  // not from 22:00

        /// <summary>The player's real win reward, so it is also true for players of the Win Reward Experiment.</summary>
        public static string Title(int winReward) => $"{winReward} Cash is waiting";

        public const string Text = "Win your next battle to earn it.";

        public static DateTime FireTime(DateTime leftAt) => AwakeHours(leftAt.AddHours(HoursAfterLeaving));

        /// <summary>Moves a night time to 09:00 in the morning. Never wake anyone up.</summary>
        public static DateTime AwakeHours(DateTime time)
        {
            if (time.Hour < FirstHour) return time.Date.AddHours(FirstHour);             // 03:00 → 09:00 the same day
            if (time.Hour >= LastHour) return time.Date.AddDays(1).AddHours(FirstHour);  // 23:30 → 09:00 the next day
            return time;
        }
    }
}
