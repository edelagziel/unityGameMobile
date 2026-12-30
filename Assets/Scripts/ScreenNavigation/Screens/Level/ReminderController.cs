using System;
using Game.Services.Config;
using Game.Services.Notifications;
using Game.Services.Settings;
using VContainer.Unity;

namespace Game.ScreenNavigation
{
    /// <summary>
    /// When we ask for the notification permission (DECISIONS.md, 2026-12-27): after a won battle,
    /// behind our own question. Only a Yes opens Android's dialog.
    /// </summary>
    public sealed class ReminderController : IStartable, IDisposable
    {
        /// <summary>After "Not now" we wait this long before we ask again.</summary>
        public static readonly TimeSpan AskAgainAfter = TimeSpan.FromDays(3);

        private readonly LevelView view;
        private readonly ISettingsService settings;
        private readonly INotificationService notifications;
        private bool started;

        public ReminderController(LevelView view, ISettingsService settings, INotificationService notifications)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        }

        public void Start()
        {
            if (started) return;
            started = true;
            view.Finished += OnBattleFinished;
            view.ReminderAnswered += OnAnswered;
        }

        public void Dispose()
        {
            if (!started) return;
            started = false;
            view.Finished -= OnBattleFinished;
            view.ReminderAnswered -= OnAnswered;
        }

        private void OnBattleFinished(BattleOutcome outcome)
        {
            bool mayAsk = !settings.RemindersOn && DateTime.UtcNow >= settings.AskReminderAfter;
            if (outcome == BattleOutcome.Win && mayAsk) view.ShowReminderQuestion();
        }

        private async void OnAnswered(bool yes)
        {
            view.HideReminderQuestion();
            if (!yes)
            {
                settings.AskReminderAfter = DateTime.UtcNow + AskAgainAfter;
                return;
            }

            bool allowed = await notifications.AskPermissionAsync();
            settings.RemindersOn = allowed;
            // "Don't allow" in Android's own dialog is a clear no, so we do not ask again.
            if (!allowed) settings.AskReminderAfter = DateTime.MaxValue;
        }
    }
}
