using System;
using Game.Services;
using Game.Services.Backend;
using Game.Services.Haptics;
using Game.Services.Settings;
using VContainer.Unity;

namespace Game.ScreenNavigation
{
    public sealed class SettingsController : IStartable, IDisposable
    {
        private readonly SettingsView view;
        private readonly IScreenNavigator navigator;
        private readonly SettingsModel model;
        private readonly UgsService ugs;
        private readonly IGameRestart restart;
        private readonly ISettingsService settings;
        private readonly IHapticsService haptics;
        private bool started;

        public SettingsController(SettingsView view, IScreenNavigator navigator, SettingsModel model,
            UgsService ugs, IGameRestart restart, ISettingsService settings, IHapticsService haptics)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
            this.model = model ?? throw new ArgumentNullException(nameof(model));
            this.ugs = ugs ?? throw new ArgumentNullException(nameof(ugs));
            this.restart = restart ?? throw new ArgumentNullException(nameof(restart));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.haptics = haptics ?? throw new ArgumentNullException(nameof(haptics));
        }

        public void Start()
        {
            if (started) return;
            started = true;
            view.ShowSoundEnabled(model.SoundEnabled);
            view.ShowVibrationOn(settings.VibrationOn);
            view.ShowPlayerId(ugs.PlayerId);
            view.BackPressed += OnBackPressed;
            view.SoundChanged += OnSoundChanged;
            view.VibrationChanged += OnVibrationChanged;
            view.Shown += OnShown;
            view.CreateAccountPressed += OnCreateAccount;
            view.SignInPressed += OnSignIn;
        }

        public void Dispose()
        {
            if (!started) return;
            started = false;
            view.BackPressed -= OnBackPressed;
            view.SoundChanged -= OnSoundChanged;
            view.VibrationChanged -= OnVibrationChanged;
            view.Shown -= OnShown;
            view.CreateAccountPressed -= OnCreateAccount;
            view.SignInPressed -= OnSignIn;
        }

        private void OnBackPressed() => navigator.Pop();
        private void OnSoundChanged(bool enabled) => model.SetSoundEnabled(enabled);

        private void OnVibrationChanged(bool on)
        {
            settings.VibrationOn = on;
            haptics.Play(Haptic.Tap); // turned on: feel it at once. Turned off: nothing happens.
        }

        // The ID can change after Home opened: the game started offline and signed in later,
        // or the player signed in to an account. So read it again every time the screen opens.
        private void OnShown() => view.ShowPlayerId(ugs.PlayerId);

        // Phone 1: keep this player and add a password to it. The Player ID and the progress stay.
        private async void OnCreateAccount(string username, string password)
        {
            string problem = AccountRules.Check(username, password);
            if (problem != null)
            {
                view.ShowAccountStatus(problem);
                return;
            }

            view.SetAccountBusy(true);
            view.ShowAccountStatus("Creating your account...");
            string error = await ugs.AddUsernamePasswordAsync(username, password);
            if (!started) return; // the screen closed while we waited
            view.SetAccountBusy(false);
            view.ShowAccountStatus(error ?? $"Account created: {username}. Your progress is safe.");
            view.ShowPlayerId(ugs.PlayerId);
        }

        // Phone 2, or after a reinstall: switch to the account, then restart so every service loads its progress.
        private async void OnSignIn(string username, string password)
        {
            string problem = AccountRules.Check(username, password);
            if (problem != null)
            {
                view.ShowAccountStatus(problem);
                return;
            }

            view.SetAccountBusy(true);
            view.ShowAccountStatus("Signing in...");
            string error = await ugs.SignInWithUsernamePasswordAsync(username, password);
            if (!started) return;
            if (error != null)
            {
                view.SetAccountBusy(false);
                view.ShowAccountStatus(error);
                view.ShowPlayerId(ugs.PlayerId);
                return;
            }

            view.ShowAccountStatus("Signed in. Loading your progress...");
            restart.Restart();
        }
    }
}
