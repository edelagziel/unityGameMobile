using System.Threading.Tasks;

namespace Game.Services.Notifications
{
    /// <summary>The return reminder. The rule (when, what text, how often) is in <see cref="ReminderRule"/>.</summary>
    public interface INotificationService
    {
        /// <summary>
        /// Shows Android's permission dialog and returns true if the player allows notifications.
        /// Call it only after a Yes to our own question: Android lets us ask only twice.
        /// </summary>
        Task<bool> AskPermissionAsync();

        /// <summary>Schedules the one reminder and replaces the old one. Does nothing when reminders are off.</summary>
        void ScheduleReminder();

        /// <summary>Removes the waiting reminder and any reminder already on the screen.</summary>
        void CancelAll();
    }
}
