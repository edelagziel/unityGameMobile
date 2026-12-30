using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.ScreenNavigation
{
    /// <summary>
    /// A "Watch ad: +N" button. It only shows and reports taps, so any screen can have one.
    /// <see cref="RewardedOffer"/> decides when it is on and what it pays.
    /// </summary>
    public sealed class RewardedAdButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text label;
        [Tooltip("{0} is the Cash the ad pays.")]
        [SerializeField] private string text = "Watch ad: +{0}";

        public event Action Pressed;

        public bool IsShown => gameObject.activeSelf;
        public bool IsOn => button != null && button.interactable;

        // The button starts hidden, so this runs the first time it is shown, before any tap on it.
        private void Awake()
        {
            if (button == null || label == null)
            {
                Debug.LogError("RewardedAdButton needs the Button and its Label.", this);
                return;
            }
            button.onClick.AddListener(OnClicked);
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(OnClicked);
        }

        public void Show(int cash)
        {
            if (label != null) label.text = string.Format(text, cash);
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>Off: the button is grey and does not react to a tap.</summary>
        public void SetOn(bool on)
        {
            if (button != null) button.interactable = on;
        }

        private void OnClicked() => Pressed?.Invoke();
    }
}
