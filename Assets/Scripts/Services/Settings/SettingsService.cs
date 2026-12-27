using System;
using Game.Services.Save;

namespace Game.Services.Settings
{
    /// <summary>
    /// Keeps the settings on this phone only, not in the cloud save: Android's notification permission
    /// is per phone too, and a changed toggle must not make an old save look newer than the cloud copy.
    /// </summary>
    public sealed class SettingsService : ISettingsService
    {
        private const string VibrationKey = "settings.vibration";
        private const string RemindersKey = "settings.reminders";
        private const string AskReminderAfterKey = "settings.ask_reminder_after";

        private readonly ISaveService device;

        /// <param name="device">The device storage (PlayerPrefs in the game).</param>
        public SettingsService(ISaveService device) =>
            this.device = device ?? throw new ArgumentNullException(nameof(device));

        public bool VibrationOn
        {
            get => device.Load(VibrationKey, true);
            set => device.Save(VibrationKey, value);
        }

        public bool RemindersOn
        {
            get => device.Load(RemindersKey, false);
            set => device.Save(RemindersKey, value);
        }

        // JsonUtility cannot save a DateTime, so it is stored as a number (ticks).
        public DateTime AskReminderAfter
        {
            get => new DateTime(device.Load(AskReminderAfterKey, 0L), DateTimeKind.Utc);
            set => device.Save(AskReminderAfterKey, value.Ticks);
        }
    }
}
