using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.ScreenNavigation
{
    /// <summary>
    /// Our own "Want a reminder?" question, inside the battle result.
    /// Android's permission dialog opens only after a Yes here.
    /// </summary>
    public sealed class ReminderQuestion : MonoBehaviour
    {
        [SerializeField] private Button yesButton;
        [SerializeField] private Button notNowButton;

        /// <summary>True for Yes, false for Not now.</summary>
        public event Action<bool> Answered;

        public bool IsShown => gameObject.activeSelf;

        // The question starts hidden, so this runs the first time it is shown, before any tap on it.
        private void Awake()
        {
            if (yesButton == null || notNowButton == null)
            {
                Debug.LogError("ReminderQuestion needs the Yes and Not now buttons.", this);
                return;
            }
            yesButton.onClick.AddListener(OnYesClicked);
            notNowButton.onClick.AddListener(OnNotNowClicked);
        }

        private void OnDestroy()
        {
            if (yesButton != null) yesButton.onClick.RemoveListener(OnYesClicked);
            if (notNowButton != null) notNowButton.onClick.RemoveListener(OnNotNowClicked);
        }

        public void Show() => gameObject.SetActive(true);
        public void Hide() => gameObject.SetActive(false);

        private void OnYesClicked() => Answered?.Invoke(true);
        private void OnNotNowClicked() => Answered?.Invoke(false);
    }
}
