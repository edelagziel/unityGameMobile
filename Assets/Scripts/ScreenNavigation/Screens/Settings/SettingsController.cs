using System;
using Game.Services.Backend;
using VContainer.Unity;

namespace Game.ScreenNavigation
{
    public sealed class SettingsController : IStartable, IDisposable
    {
        private readonly SettingsView view;
        private readonly IScreenNavigator navigator;
        private readonly SettingsModel model;
        private readonly UgsService ugs;
        private bool started;

        public SettingsController(SettingsView view, IScreenNavigator navigator, SettingsModel model, UgsService ugs)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
            this.model = model ?? throw new ArgumentNullException(nameof(model));
            this.ugs = ugs ?? throw new ArgumentNullException(nameof(ugs));
        }

        public void Start()
        {
            if (started) return;
            started = true;
            view.ShowSoundEnabled(model.SoundEnabled);
            // Bootstrap signs in before Home opens, so the ID is ready here (null when offline).
            view.ShowPlayerId(ugs.PlayerId);
            view.BackPressed += OnBackPressed;
            view.SoundChanged += OnSoundChanged;
        }

        public void Dispose()
        {
            if (!started) return;
            started = false;
            view.BackPressed -= OnBackPressed;
            view.SoundChanged -= OnSoundChanged;
        }

        private void OnBackPressed() => navigator.Pop();
        private void OnSoundChanged(bool enabled) => model.SetSoundEnabled(enabled);
    }
}
