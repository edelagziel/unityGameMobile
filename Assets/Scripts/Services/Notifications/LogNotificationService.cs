using System;
using System.Threading.Tasks;
using Game.Services.Config;
using Game.Services.Settings;
using UnityEngine;

namespace Game.Services.Notifications
{
    /// <summary>Reminders in the Editor: the Console shows what the phone would do, with the real time and text.</summary>
    public sealed class LogNotificationService : INotificationService
    {
        private readonly ISettingsService settings;
        private readonly IConfigService config;

        public LogNotificationService(ISettingsService settings, IConfigService config)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public Task<bool> AskPermissionAsync()
        {
            Debug.Log("Reminder: Android asks for permission here. The Editor answers Allow.");
            return Task.FromResult(true);
        }

        public void ScheduleReminder()
        {
            if (!settings.RemindersOn) return;
            string title = ReminderRule.Title(config.Economy.BattleRewards.Win);
            Debug.Log($"Reminder: set for {ReminderRule.FireTime(DateTime.Now):yyyy-MM-dd HH:mm} · {title} · {ReminderRule.Text}");
        }

        public void CancelAll() => Debug.Log("Reminder: cancelled");
    }
}
