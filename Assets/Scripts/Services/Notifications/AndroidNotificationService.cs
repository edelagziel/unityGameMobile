using System;
using System.Threading;
using System.Threading.Tasks;
using Game.Services.Config;
using Game.Services.Settings;
using Unity.Notifications.Android;
using UnityEngine;

namespace Game.Services.Notifications
{
    /// <summary>
    /// Reminders on the phone, with Unity's Mobile Notifications package. The phone keeps the reminder,
    /// so it works offline and after the game was killed. The only class that calls AndroidNotificationCenter.
    /// </summary>
    public sealed class AndroidNotificationService : INotificationService, IInitializableService
    {
        private const string ChannelId = "reminders";
        private const string SmallIcon = "icon_0"; // Project Settings > Mobile Notifications > Notification Icons

        private readonly ISettingsService settings;
        private readonly IConfigService config;

        public AndroidNotificationService(ISettingsService settings, IConfigService config)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public Task InitializeAsync(CancellationToken cancellation)
        {
            try
            {
                // Without a channel Android 8+ shows nothing. The player sees this name in the phone's settings.
                AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(
                    ChannelId, "Reminders", "One reminder, a day after you play", Importance.Default));
                CancelAll(); // the game was just opened, so an old reminder is not true anymore
            }
            catch (Exception exception)
            {
                Debug.LogException(exception); // the game works without reminders too
            }
            return Task.CompletedTask;
        }

        public async Task<bool> AskPermissionAsync()
        {
            var request = new PermissionRequest(); // Android 13+: the system dialog. Older phones: allowed at once.
            while (request.Status == PermissionStatus.RequestPending) await Awaitable.NextFrameAsync();
            return request.Status == PermissionStatus.Allowed;
        }

        public void ScheduleReminder()
        {
            CancelAll();                       // first cancel, so there is never more than one
            if (!settings.RemindersOn) return; // the player did not say yes

            // A Development Build reminds after 10 seconds, so we can test it. A release build follows the rule.
            var fireTime = Debug.isDebugBuild
                ? DateTime.Now.AddSeconds(10)
                : ReminderRule.FireTime(DateTime.Now);

            string title = ReminderRule.Title(config.Economy.BattleRewards.Win);
            var reminder = new AndroidNotification(title, ReminderRule.Text, fireTime) { SmallIcon = SmallIcon };
            AndroidNotificationCenter.SendNotification(reminder, ChannelId);
        }

        public void CancelAll() => AndroidNotificationCenter.CancelAllNotifications();
    }
}
