using System;

namespace Game.Services.Settings
{
    /// <summary>The player's choices on this phone. Each one is saved the moment it changes.</summary>
    public interface ISettingsService
    {
        /// <summary>The Vibration toggle in Settings. On by default.</summary>
        bool VibrationOn { get; set; }

        /// <summary>True after the player said Yes to our question and allowed notifications.</summary>
        bool RemindersOn { get; set; }

        /// <summary>We may show our "Want a reminder?" question again only after this time (UTC).</summary>
        DateTime AskReminderAfter { get; set; }
    }
}
