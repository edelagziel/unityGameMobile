using System;
using System.Threading;
using System.Threading.Tasks;
using Game.Services.Settings;
using UnityEngine;
using UnityEngine.Android;

namespace Game.Services.Haptics
{
    /// <summary>
    /// Haptics on the phone. C# calls Android's Java classes Vibrator and VibrationEffect through JNI
    /// (Java Native Interface; in Unity: AndroidJavaObject). The names are strings, so a typo compiles and fails only on the phone.
    /// Needs the VIBRATE permission in Assets/Plugins/Android/AndroidManifest.xml.
    /// </summary>
    public sealed class AndroidHaptics : IHapticsService, IInitializableService
    {
        private readonly ISettingsService settings;
        private AndroidJavaObject vibrator;       // the phone's Vibrator
        private AndroidJavaClass vibrationEffect; // the class VibrationEffect

        public AndroidHaptics(ISettingsService settings) =>
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));

        // Look both up once and keep them: a JNI lookup on every tap would be slow.
        public Task InitializeAsync(CancellationToken cancellation)
        {
            try
            {
                vibrator = AndroidApplication.currentActivity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                vibrationEffect = new AndroidJavaClass("android.os.VibrationEffect");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception); // the game works without haptics too
            }
            return Task.CompletedTask;
        }

        public void Play(Haptic haptic)
        {
            if (!settings.VibrationOn || vibrator == null || vibrationEffect == null) return;

            // Our moment → Android's constant. Each phone tunes these effects for its own motor.
            string name = haptic switch
            {
                Haptic.Win => "EFFECT_HEAVY_CLICK",
                Haptic.BattleStart => "EFFECT_CLICK",
                _ => "EFFECT_TICK"
            };

            try
            {
                int id = vibrationEffect.GetStatic<int>(name);
                using var effect = vibrationEffect.CallStatic<AndroidJavaObject>("createPredefined", id);
                vibrator.Call("vibrate", effect);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception); // a missing vibration must never stop a battle
            }
        }
    }
}
