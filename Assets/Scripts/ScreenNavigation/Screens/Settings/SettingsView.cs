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
        [Tooltip("Shows the signed-in player's ID (Unity Authentication).")]
        [SerializeField] private TMP_Text playerIdLabel;
        public event Action BackPressed;
        public event Action<bool> SoundChanged;
        /// <summary>Raised each time the screen opens, so the controller can show fresh data.</summary>
        public event Action Shown;

        private void Awake()
        {
            if (backButton == null)
            {
                Debug.LogError("SettingsView needs a Back button reference.", this);
                return;
            }
            backButton.onClick.AddListener(OnBackClicked);
            if (soundToggle != null) soundToggle.onValueChanged.AddListener(OnSoundChanged);
        }

        private void OnDestroy()
        {
            if (backButton != null) backButton.onClick.RemoveListener(OnBackClicked);
            if (soundToggle != null) soundToggle.onValueChanged.RemoveListener(OnSoundChanged);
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

        /// <summary>Shows the player's ID, or "offline" when the player is not signed in.</summary>
        public void ShowPlayerId(string playerId)
        {
            if (playerIdLabel == null) return;
            playerIdLabel.text = string.IsNullOrEmpty(playerId) ? "Player ID: offline" : $"Player ID: {playerId}";
        }

        private void OnBackClicked() => BackPressed?.Invoke();
        private void OnSoundChanged(bool enabled) => SoundChanged?.Invoke(enabled);
    }
}
