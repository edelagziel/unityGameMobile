using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.ScreenNavigation
{
    public sealed class SettingsView : ScreenView
    {
        [SerializeField] private Button backButton;
        [SerializeField] private Toggle soundToggle;
        [SerializeField] private Toggle vibrationToggle;
        [Tooltip("Shows the signed-in player's ID (Unity Authentication).")]
        [SerializeField] private TMP_Text playerIdLabel;
        [Header("Account (username + password)")]
        [SerializeField] private TMP_InputField usernameInput;
        [SerializeField] private TMP_InputField passwordInput;
        [SerializeField] private Button createAccountButton;
        [SerializeField] private Button signInButton;
        [SerializeField] private TMP_Text accountStatusLabel;
        public event Action BackPressed;
        public event Action<bool> SoundChanged;
        public event Action<bool> VibrationChanged;
        /// <summary>Raised each time the screen opens, so the controller can show fresh data.</summary>
        public event Action Shown;
        /// <summary>"Create account": add a username and password to this player. Gives username, password.</summary>
        public event Action<string, string> CreateAccountPressed;
        /// <summary>"Sign in": switch to an existing account. Gives username, password.</summary>
        public event Action<string, string> SignInPressed;

        private void Awake()
        {
            if (backButton == null)
            {
                Debug.LogError("SettingsView needs a Back button reference.", this);
                return;
            }
            if (vibrationToggle == null) Debug.LogError("SettingsView needs the Vibration toggle.", this);
            backButton.onClick.AddListener(OnBackClicked);
            if (soundToggle != null) soundToggle.onValueChanged.AddListener(OnSoundChanged);
            if (vibrationToggle != null) vibrationToggle.onValueChanged.AddListener(OnVibrationChanged);
            if (createAccountButton != null) createAccountButton.onClick.AddListener(OnCreateAccountClicked);
            if (signInButton != null) signInButton.onClick.AddListener(OnSignInClicked);
        }

        private void OnDestroy()
        {
            if (backButton != null) backButton.onClick.RemoveListener(OnBackClicked);
            if (soundToggle != null) soundToggle.onValueChanged.RemoveListener(OnSoundChanged);
            if (vibrationToggle != null) vibrationToggle.onValueChanged.RemoveListener(OnVibrationChanged);
            if (createAccountButton != null) createAccountButton.onClick.RemoveListener(OnCreateAccountClicked);
            if (signInButton != null) signInButton.onClick.RemoveListener(OnSignInClicked);
        }

        public override void Show()
        {
            base.Show();
            Shown?.Invoke();
        }

        public void ShowSoundEnabled(bool enabled)
        {
            if (soundToggle != null) soundToggle.SetIsOnWithoutNotify(enabled);
        }

        public void ShowVibrationOn(bool on)
        {
            if (vibrationToggle != null) vibrationToggle.SetIsOnWithoutNotify(on);
        }

        /// <summary>Shows the player's ID, or "offline" when the player is not signed in.</summary>
        public void ShowPlayerId(string playerId)
        {
            if (playerIdLabel == null) return;
            playerIdLabel.text = string.IsNullOrEmpty(playerId) ? "Player ID: offline" : $"Player ID: {playerId}";
        }

        public void ShowAccountStatus(string message)
        {
            if (accountStatusLabel != null) accountStatusLabel.text = message ?? string.Empty;
        }

        /// <summary>Disables the account buttons while a request is on its way, so it is not sent twice.</summary>
        public void SetAccountBusy(bool busy)
        {
            if (createAccountButton != null) createAccountButton.interactable = !busy;
            if (signInButton != null) signInButton.interactable = !busy;
        }

        private string Username => usernameInput != null ? usernameInput.text.Trim() : string.Empty;
        private string Password => passwordInput != null ? passwordInput.text : string.Empty;

        private void OnCreateAccountClicked() => CreateAccountPressed?.Invoke(Username, Password);
        private void OnSignInClicked() => SignInPressed?.Invoke(Username, Password);
        private void OnBackClicked() => BackPressed?.Invoke();
        private void OnSoundChanged(bool enabled) => SoundChanged?.Invoke(enabled);
        private void OnVibrationChanged(bool on) => VibrationChanged?.Invoke(on);
    }
}
