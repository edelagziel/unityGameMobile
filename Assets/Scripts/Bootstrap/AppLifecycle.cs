using System;
using Game.Services;
using Game.Services.Ads;
using Game.Services.Notifications;
using Game.Services.Save;
using UnityEngine;
using VContainer;

namespace Game.Bootstrap
{
    /// <summary>
    /// What the game does when the player leaves and when they come back.
    /// Android can kill the game in the background and sends no message then (no OnApplicationQuit),
    /// so everything important happens here, on the way out.
    /// Lives under the Bootstrap object, so it works in every scene.
    /// </summary>
    public sealed class AppLifecycle : MonoBehaviour, IAppLifecycle
    {
        private ISaveService save;
        private INotificationService notifications;
        private IAdsService ads;

        public event Action Returned;

        // A MonoBehaviour has no constructor of its own, so VContainer calls this method instead.
        [Inject]
        public void Construct(ISaveService save, INotificationService notifications, IAdsService ads)
        {
            this.save = save;
            this.notifications = notifications;
            this.ads = ads;
        }

        // Focus lost: the notification shade, a dialog, or the start of leaving. Saving is cheap, so save.
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) save.SaveNow();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                save.SaveNow();                   // the last message Android promises us
                // A full-screen ad pauses the game too, but the player did not leave.
                if (!ads.IsShowing) notifications.ScheduleReminder(); // one reminder, for tomorrow
            }
            else
            {
                notifications.CancelAll();        // the player is back, so the reminder is not true anymore
                Returned?.Invoke();               // a running battle shows the pause screen
            }
        }
    }
}
