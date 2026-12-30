using System;
using Game.Services.Settings;
using UnityEngine;

namespace Game.Services.Haptics
{
    /// <summary>Haptics in the Editor, which has no Java and no motor: every moment is a line in the Console.</summary>
    public sealed class LogHaptics : IHapticsService
    {
        private readonly ISettingsService settings;

        public LogHaptics(ISettingsService settings) =>
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));

        public void Play(Haptic haptic)
        {
            if (settings.VibrationOn) Debug.Log($"Haptic: {haptic}");
        }
    }
}
